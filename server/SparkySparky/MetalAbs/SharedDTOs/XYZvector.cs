namespace MetalAbs.SharedDTOs
{
    public class XYZvector
    {
        public XYZvector() {}

        public XYZvector(float x, float y) {
            X = x;
            Y = y;
        }

        public XYZvector(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public float X { get; set; } = 0;
        public float Y { get; set; } = 0;
        public float Z { get; set; } = 0;
    }
}
