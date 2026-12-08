using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Threading.Channels;
using TheThirdEye;
using MetalAbs.SharedDTOs;
using BadgermoleGeoAtlas;
using MetalAbs.SharedMocks;
using MetalAbs.SharedServices;

namespace TheThirdEye.Tests
{
    public class UpSteamTests
    {
        private readonly UpSteam<XyzGeometry> upSteam;
        private readonly UpSteam<double[]> doubleUpSteam;

        public UpSteamTests()
        {
            //var streamMock = new GeoStreamDataValidator<XyzGeometry>([new XyzGeometry(0, 0)]);
            //this.upSteam = new UpSteam<XyzGeometry>(streamMock, streamMock);

            IStreamHandlerService<double[], StreamMock> sensorStreamMock = new SensorTelemetryStreamMock();
            var mockStreamValidator = new MockStreamDataValidator<double[]>(sensorStreamMock.GeoStreamEnumerator);
            this.doubleUpSteam = new UpSteam<double[]>(sensorStreamMock, mockStreamValidator);
        }

        [Fact]
        public async Task ReadGeoLocationStream_ReturnsArray()
        {
            Channel<XyzGeometry> channel = Channel.CreateUnbounded<XyzGeometry>();
            channel.Writer.TryWrite(new XyzGeometry(0, 0));
            XyzGeometry? result = await upSteam.ReadGeoLocationStream(channel);
            Assert.NotNull(result);
        }

        [Fact]
        public async Task ProcessGeoLocationStream_DoesNotThrow()
        {
            XyzGeometry geoData = new XyzGeometry(0, 0);
            var ex = Record.ExceptionAsync(() => upSteam.ProcessGeoLocationStream(geoData));
            Assert.Null(await ex);
        }

        [Fact]
        public async Task ProduceGeoLocationStream_DoesNotThrow()
        {
            Channel<XyzGeometry> channel = Channel.CreateUnbounded<XyzGeometry>();
            var ex = Record.ExceptionAsync(async () => await upSteam.ProduceGeoLocationStream(channel, new XyzGeometry(0, 0)));
            Assert.Null(await ex);
        }

        [Fact]
        public async Task DoubleReadLocationStream_ReturnsArray()
        {
            Channel<double[]> channel = Channel.CreateUnbounded<double[]>();
            channel.Writer.TryWrite(new double[] { 0, 0 });
            double[]? result = await doubleUpSteam.ReadGeoLocationStream(channel);
            Assert.NotNull(result);
        }

        [Fact]
        public async Task DoubleProcessLocationStream_DoesNotThrow()
        {
            double[] geoData = new double[] { 0, 0 };
            var ex = Record.ExceptionAsync(() => doubleUpSteam.ProcessGeoLocationStream(geoData));
            Assert.Null(await ex);
        }

        [Fact]
        public async Task DoubleProcessLocationStream_ReturnsArray()
        {
            double[] geoData = new double[] { 0, 0 };
            var res = await doubleUpSteam.ProcessGeoLocationStream(geoData);
            Assert.NotNull(res);
            Assert.IsType<double[]>(res);
        }

        [Fact]
        public async Task DoubleProduceLocationStream_DoesNotThrow()
        {
            Channel<double[]> channel = Channel.CreateUnbounded<double[]>();
            var ex = Record.ExceptionAsync(async () => await doubleUpSteam.ProduceGeoLocationStream(channel, new double[] { 0, 0 }));
            Assert.Null(await ex);
        }
    }
}
