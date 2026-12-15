using LanguageExt;
using MetalLimb;
using Microsoft.AspNetCore.Mvc;
using SparkySparky.Controllers;
using SparkySparky.Services;

namespace SparkySparky.Tests
{
    public sealed class MetalLimbServiceTests
    {
        [Fact]
        public async Task IsAlive_Works()
        {
            IFullMetalFingerMock fingerMock = new FullMetalFingerMock();
            MetalLimbService service = new MetalLimbService(fingerMock);

            Assert.True(service.IsSensorAlive());

            Fin<Unit> sensorAffResult = await service.SensorIsAlive().Run();
            Assert.True(sensorAffResult.IsSucc);
        }
    }
}
