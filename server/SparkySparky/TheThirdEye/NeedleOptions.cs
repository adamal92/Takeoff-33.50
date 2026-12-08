namespace TheThirdEye
{
    public sealed class NeedleOptions
    {
        public int WorkerCount { get; set; } = Math.Max(1, Environment.ProcessorCount);

        public int BufferCapacity { get; set; } = 256;
    }
}
