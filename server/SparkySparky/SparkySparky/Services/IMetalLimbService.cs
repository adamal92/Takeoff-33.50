namespace SparkySparky.Services
{
    public interface IMetalLimbService
    {
        /// <summary>
        /// Logs a confirmation that the sensor is alive to the console.
        /// </summary>
        public void SensorIsAlive();

        /// <summary>
        /// Determines whether the sensor is alive.
        /// </summary>
        /// <returns><see langword="true"/> if the sensor is alive; otherwise, <see langword="false"/>.</returns>
        public bool IsSensorAlive();
    }
}
