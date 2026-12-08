using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MetalAbs.SharedServices
{
    public interface IStreamDataValidator<T, UStream> : IStreamHandlerService<T, UStream> where UStream : Stream
    {
        /// <summary>
        /// Validates the provided data.
        /// </summary>
        /// <param name="data">The data to validate.</param>
        /// <returns>A boolean indicating whether the data is valid.</returns>
        public bool IsValid(T data);

        /// <summary>
        /// Stops the stream if the provided data is invalid.
        /// </summary>
        /// <param name="data">The data to validate.</param>
        public void StopStreamWhenInvalid(T data);

        /// <summary>
        /// Validates the provided data against a provided predicate.
        /// </summary>
        /// <param name="data">The data to validate.</param>
        /// <param name="predicate">The predicate to use for validation.</param>
        /// <returns>A boolean indicating whether the data is valid.</returns>
        public bool Validate(T data, Func<T, bool> predicate);
    }
}
