using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Reactive.Linq;
using MetalAbs.SharedServices;

namespace BadgermoleGeoAtlas
{
    public class GeoStreamDataValidator<T> : StreamDataValidator<T>
        where T : IGeography
    {
        public GeoStreamDataValidator(IEnumerable<T> geoStream) : base(geoStream) {}

        public new bool IsValid(T data) => data.FormatName != null;
    }
}
