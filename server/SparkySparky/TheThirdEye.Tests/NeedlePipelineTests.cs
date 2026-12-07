using TheThirdEye;

namespace TheThirdEye.Tests;

public sealed class NeedlePipelineTests
{
    [Fact]
    public async Task ProcessAsync_ProcessesConcurrentlyAndPreservesInputOrder()
    {
        var activeWorkers = 0;
        var maximumWorkers = 0;
        var needle = new NeedlePipeline<int, int>(
            async (value, cancellationToken) =>
            {
                var active = Interlocked.Increment(ref activeWorkers);
                UpdateMaximum(ref maximumWorkers, active);
                try
                {
                    await Task.Delay(value == 1 ? 60 : 5, cancellationToken);
                    return value * 10;
                }
                finally
                {
                    Interlocked.Decrement(ref activeWorkers);
                }
            },
            new NeedleOptions { WorkerCount = 3, BufferCapacity = 3 });

        var results = await CollectAsync(needle.ProcessAsync(AsAsyncEnumerable([1, 2, 3, 4])));

        Assert.Equal([10, 20, 30, 40], results);
        Assert.True(maximumWorkers > 1, $"Observed maximum concurrency was {maximumWorkers}.");
    }

    [Fact]
    public async Task ProcessAsync_PropagatesProcessorErrors()
    {
        var needle = new NeedlePipeline<int, int>(
            (value, _) => value == 2
                ? ValueTask.FromException<int>(new InvalidOperationException("processing failed"))
                : ValueTask.FromResult(value),
            new NeedleOptions { WorkerCount = 1, BufferCapacity = 1 });

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await CollectAsync(needle.ProcessAsync(AsAsyncEnumerable([1, 2, 3]))));

        Assert.Equal("processing failed", exception.Message);
    }

    [Fact]
    public async Task ProcessAsync_PropagatesSourceErrors()
    {
        var needle = new NeedlePipeline<int, int>(
            (value, _) => ValueTask.FromResult(value),
            new NeedleOptions { WorkerCount = 1, BufferCapacity = 1 });

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await CollectAsync(needle.ProcessAsync(ThrowingStream())));

        Assert.Equal("source failed", exception.Message);
    }

    [Fact]
    public async Task ProcessAsync_CancelsActiveWorkers()
    {
        var processingStarted = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var needle = new NeedlePipeline<int, int>(
            async (_, cancellationToken) =>
            {
                processingStarted.SetResult(true);
                await Task.Delay(Timeout.Infinite, cancellationToken);
                return 0;
            },
            new NeedleOptions { WorkerCount = 1, BufferCapacity = 1 });
        using var cancellation = new CancellationTokenSource();
        var processing = CollectAsync(
            needle.ProcessAsync(AsAsyncEnumerable([1]), cancellation.Token));

        await processingStarted.Task;
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => processing);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    public void Constructor_RejectsInvalidOptions(int workerCount, int bufferCapacity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new NeedlePipeline<int, int>(
            (value, _) => ValueTask.FromResult(value),
            new NeedleOptions { WorkerCount = workerCount, BufferCapacity = bufferCapacity }));
    }

    private static async Task<List<T>> CollectAsync<T>(IAsyncEnumerable<T> stream)
    {
        var results = new List<T>();
        await foreach (var item in stream)
        {
            results.Add(item);
        }

        return results;
    }

    private static async IAsyncEnumerable<T> AsAsyncEnumerable<T>(IEnumerable<T> values)
    {
        foreach (var value in values)
        {
            yield return value;
            await Task.Yield();
        }
    }

    private static async IAsyncEnumerable<int> ThrowingStream()
    {
        yield return 1;
        await Task.Yield();
        throw new InvalidOperationException("source failed");
    }

    private static void UpdateMaximum(ref int maximum, int value)
    {
        int observed;
        do
        {
            observed = maximum;
            if (value <= observed)
            {
                return;
            }
        }
        while (Interlocked.CompareExchange(ref maximum, value, observed) != observed);
    }
}
