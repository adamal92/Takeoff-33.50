using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Reactive.Linq;
using MetalAbs.SharedServices;

namespace MetalAbs.SharedMocks
{
    public class MockStreamDataValidator<T> : StreamDataValidator<T>
    {
        public MockStreamDataValidator(IEnumerable<T> geoStream) : base(geoStream) {}

        public MockStreamDataValidator(IAsyncEnumerable<T> geoStream) : base(geoStream) {}

        public new bool IsValid(T data) => data != null;
    }
}
