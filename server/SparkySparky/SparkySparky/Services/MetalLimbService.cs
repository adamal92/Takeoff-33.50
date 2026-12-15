using LanguageExt;
using MetalLimb;

namespace SparkySparky.Services
{
    public sealed class MetalLimbService : IMetalLimbService
    {
        private readonly IFullMetalFingerMock fingerMock;

        public MetalLimbService(IFullMetalFingerMock fingerMock)
        {
            this.fingerMock = fingerMock;
        }

        void IMetalLimbService.SensorIsAlive()
        {
            SensorIsAlive().Run().GetAwaiter().GetResult();
        }

        public Aff<Unit> SensorIsAlive()
        {
            return Prelude.Aff<Unit>(async () =>
            {
                await ValueTask.CompletedTask;
                fingerMock.SensorIsAlive();
                return Unit.Default;
            });
        }

        /// <summary>
        /// Determines whether the sensor is alive.
        /// Wraps the call to the mock's IsSensorAlive method using LanguageExt and returns the result.
        /// </summary>
        /// <returns><see langword="true"/> if the sensor is alive; otherwise, <see langword="false"/>.</returns>
        public bool IsSensorAlive()
        {
            Try<bool> isAlive = () => fingerMock.IsSensorAlive();
            return isAlive.IfFail(false);
        }
    }
}
