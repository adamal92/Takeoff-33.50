using MetalAbs.SharedDTOs;
using MetalAbs.SharedServices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Channels;
using System.Threading.Tasks;
using System.Reactive.Linq;
using LanguageExt;
using System.Reactive.Threading.Tasks;

namespace TheThirdEye
{
    public class UpSteam<T> : IUpSteam<T>
    {
        protected readonly Channel<T> channel;

        protected readonly CancellationToken cancellationToken;

        protected readonly int chunkSize = 1000;

        protected readonly int maxQueueSize = 10000;

        protected readonly int maxRetries = 3;

        protected readonly TimeSpan retryDelay = TimeSpan.FromSeconds(1);

        protected readonly IStreamHandlerService<T, Stream> geoLocationService;

        protected readonly IStreamDataValidator<T, Stream> geoValidator;

        public UpSteam(IStreamHandlerService<T, Stream> geoLocationService, IStreamDataValidator<T, Stream> geoValidator)
        {
            this.geoLocationService = geoLocationService;
            this.channel = Channel.CreateUnbounded<T>();
            this.cancellationToken = CancellationToken.None;
            this.geoValidator = geoValidator;
        }

        public UpSteam(
            IStreamHandlerService<T, Stream> geoLocationService,
            IStreamDataValidator<T, Stream> geoValidator,
            Channel<T> channel,
            CancellationToken cancellationToken
            )
        {
            this.geoLocationService = geoLocationService;
            this.geoValidator = geoValidator;
            this.channel = channel;
            this.cancellationToken = cancellationToken;
        }

        public async Task<T?> ProcessGeoLocationStream(T geoData)
        {
            IObservable<T> validatedStream = this.geoLocationService.GeoStreamObservable
                .Where(geo => this.geoValidator.IsValid(geo))
                .Select(geo => geo);

            var isStreamNotEmpty = validatedStream is not null && (await validatedStream.Any().ToTask());
            return isStreamNotEmpty ? await validatedStream!.ToTask() : default;
        }

        public async Task ProduceGeoLocationStream(Channel<T> channel, T geoData)
        {
            await channel.Writer.WriteAsync(geoData);
        }

        public async Task<T?> ReadGeoLocationStream(Channel<T> channel)
        {
            return await this.ProcessGeoLocationStream(await channel.Reader.ReadAsync());
        }
    }
}
