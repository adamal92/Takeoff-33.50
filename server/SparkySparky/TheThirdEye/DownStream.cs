using MetalAbs.SharedDTOs;
using MetalAbs.SharedMocks;
using MetalAbs.SharedServices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace TheThirdEye
{
    public class DownStream<TData, TStream> : IDownStream<TData, TStream> where TStream : Stream
    {
        private const int ChunkSize = 1000;

        public IStreamHandlerService<TData, TStream> StreamHandler { get; protected set; }

        protected CancellationToken CancellationToken { get; private set; }

        public DownStream(IStreamHandlerService<TData, TStream> streamHandler)
            : this(streamHandler, CancellationToken.None)
        {
        }

        public DownStream(IStreamHandlerService<TData, TStream> streamHandler, CancellationToken cancellationToken)
        {
            this.StreamHandler = streamHandler;
            this.SetCancelationToken(cancellationToken);
        }

        public Stream[] ChunkGeoLocationStream()
        {
            Stream stream = this.StreamHandler.Stream;
            if (!stream.CanRead)
            {
                throw new InvalidOperationException("The geolocation stream is not readable.");
            }

            List<Stream> chunks = new();
            byte[] buffer = new byte[ChunkSize];
            int bytesInChunk = 0;

            while (true)
            {
                this.CancellationToken.ThrowIfCancellationRequested();
                int bytesRead = stream.Read(buffer, bytesInChunk, buffer.Length - bytesInChunk);

                if (bytesRead == 0)
                {
                    if (bytesInChunk > 0)
                    {
                        chunks.Add(new MemoryStream(buffer, 0, bytesInChunk, writable: false));
                    }

                    break;
                }

                bytesInChunk += bytesRead;
                if (bytesInChunk == buffer.Length)
                {
                    chunks.Add(new MemoryStream(buffer, 0, bytesInChunk, writable: false));
                    buffer = new byte[ChunkSize];
                    bytesInChunk = 0;
                }
            }

            return chunks.ToArray();
        }

        public TStream GetGeoLocationStream()
        {
            return this.StreamHandler.Stream;
        }

        public Channel<TData[]> SplitGeoLocationStream()
        {
            Channel<TData[]> channel = Channel.CreateUnbounded<TData[]>();
            _ = WriteChunksAsync(channel.Writer);
            return channel;
        }

        private async Task WriteChunksAsync(ChannelWriter<TData[]> writer)
        {
            try
            {
                List<TData> chunk = new(ChunkSize);
                await foreach (TData data in this.StreamHandler.GeoStreamEnumerator.WithCancellation(this.CancellationToken))
                {
                    chunk.Add(data);
                    if (chunk.Count == ChunkSize)
                    {
                        await writer.WriteAsync(chunk.ToArray(), this.CancellationToken);
                        chunk.Clear();
                    }
                }

                if (chunk.Count > 0)
                {
                    await writer.WriteAsync(chunk.ToArray(), this.CancellationToken);
                }

                writer.TryComplete();
            }
            catch (Exception exception)
            {
                writer.TryComplete(exception);
            }
        }

        public void StopGeoLocationStream()
        {
            this.StreamHandler.Stream.Close();
        }

        public void SetCancelationToken(CancellationToken cancellationToken)
        {
            this.CancellationToken = cancellationToken;
            this.CancellationToken.Register(() => this.StopGeoLocationStream());
        }
    }
}


//public sealed class DataReadyEventArgs(string data) : EventArgs
//{
//    public string Data { get; } = data;
//}

//public sealed class Producer
//{
//    public event EventHandler<DataReadyEventArgs>? DataReady;

//    public void Produce()
//    {
//        // Called on the producer thread; subscribers run synchronously here.
//        DataReady?.Invoke(this, new DataReadyEventArgs("hello"));
//    }
//}

//var producer = new Producer();
//producer.DataReady += (_, e) => Console.WriteLine($"Received: {e.Data}");

//var worker = new Thread(producer.Produce);
//worker.Start();

//public async Task ProcessAsync()
//{
//    cancellationToken.ThrowIfCancellationRequested();

//    await SomeOperationAsync(cancellationToken);
//}

//using var cts = new CancellationTokenSource();

//downStream.SetCancelationToken(cts.Token);

//// Later, when you want to stop the operation:
//cts.Cancel();