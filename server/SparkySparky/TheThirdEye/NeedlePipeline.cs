using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace TheThirdEye
{
    public sealed class NeedlePipeline<TInput, TOutput>
    {
        private readonly Func<TInput, CancellationToken, ValueTask<TOutput>> processItem;
        private readonly NeedleOptions options;

        public NeedlePipeline(
            Func<TInput, CancellationToken, ValueTask<TOutput>> processItem,
            NeedleOptions? options = null)
        {
            ArgumentNullException.ThrowIfNull(processItem);
            this.processItem = processItem;
            this.options = options ?? new NeedleOptions();

            if (this.options.WorkerCount <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(options),
                    "WorkerCount must be greater than zero.");
            }

            if (this.options.BufferCapacity <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(options),
                    "BufferCapacity must be greater than zero.");
            }
        }

        public IAsyncEnumerable<TOutput> ProcessAsync(
            IAsyncEnumerable<TInput> source,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(source);
            return ProcessCoreAsync(source, cancellationToken);
        }

        private async IAsyncEnumerable<TOutput> ProcessCoreAsync(
            IAsyncEnumerable<TInput> source,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            using var linkedCancellation =
                CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            var token = linkedCancellation.Token;
            var input = Channel.CreateBounded<Indexed<TInput>>(new BoundedChannelOptions(options.BufferCapacity)
            {
                FullMode = BoundedChannelFullMode.Wait,
                SingleWriter = true,
                SingleReader = false
            });
            var output = Channel.CreateBounded<Indexed<TOutput>>(new BoundedChannelOptions(options.BufferCapacity)
            {
                FullMode = BoundedChannelFullMode.Wait,
                SingleWriter = false,
                SingleReader = true
            });

            var producer = ProduceAsync(source, input.Writer, token);
            var workers = Enumerable.Range(0, options.WorkerCount)
                .Select(_ => Task.Run(
                    () => ProcessWorkerAsync(input.Reader, output.Writer, linkedCancellation, token)))
                .ToArray();
            var completion = CompleteAsync(producer, workers, output.Writer, linkedCancellation);
            var pendingResults = new SortedDictionary<long, TOutput>();
            long nextResultIndex = 0;

            try
            {
                await foreach (var result in output.Reader.ReadAllAsync(cancellationToken))
                {
                    pendingResults.Add(result.Index, result.Value);
                    while (pendingResults.TryGetValue(nextResultIndex, out var nextResult))
                    {
                        pendingResults.Remove(nextResultIndex);
                        yield return nextResult;
                        nextResultIndex++;
                    }
                }

                await completion;
            }
            finally
            {
                linkedCancellation.Cancel();
                await completion;
            }
        }

        private static async Task ProduceAsync(
            IAsyncEnumerable<TInput> source,
            ChannelWriter<Indexed<TInput>> writer,
            CancellationToken cancellationToken)
        {
            long index = 0;
            try
            {
                await foreach (var item in source.WithCancellation(cancellationToken))
                {
                    await writer.WriteAsync(new Indexed<TInput>(index, item), cancellationToken);
                    index = checked(index + 1);
                }

                writer.TryComplete();
            }
            catch (Exception exception)
            {
                writer.TryComplete(exception);
            }
        }

        private async Task ProcessWorkerAsync(
            ChannelReader<Indexed<TInput>> reader,
            ChannelWriter<Indexed<TOutput>> writer,
            CancellationTokenSource linkedCancellation,
            CancellationToken cancellationToken)
        {
            try
            {
                await foreach (var item in reader.ReadAllAsync(cancellationToken))
                {
                    var result = await processItem(item.Value, cancellationToken);
                    await writer.WriteAsync(
                        new Indexed<TOutput>(item.Index, result),
                        cancellationToken);
                }
            }
            catch (Exception exception)
            {
                var processingException = exception is ChannelClosedException
                {
                    InnerException: not null
                } channelClosed
                    ? channelClosed.InnerException
                    : exception;
                writer.TryComplete(processingException);
                if (processingException is not OperationCanceledException)
                {
                    linkedCancellation.Cancel();
                }
            }
        }

        private static async Task CompleteAsync(
            Task producer,
            Task[] workers,
            ChannelWriter<Indexed<TOutput>> outputWriter,
            CancellationTokenSource linkedCancellation)
        {
            try
            {
                await producer;
                await Task.WhenAll(workers);
                outputWriter.TryComplete();
            }
            catch (Exception exception)
            {
                outputWriter.TryComplete(exception);
                linkedCancellation.Cancel();
            }
        }

        private readonly record struct Indexed<T>(long Index, T Value);
    }

    }
