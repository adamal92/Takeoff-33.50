using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MetalAbs.SharedServices;

namespace BadgermoleGeoAtlas
{
    public abstract class GeoStreamHandlerService<T> : StreamHandlerService<T>
        where T : IGeography
    {}
}
