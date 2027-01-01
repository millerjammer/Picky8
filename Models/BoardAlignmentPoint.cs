namespace Picky8.Models
{
    public class BoardAlignmentPoint
    {
        public string Designator { get; set; } = "";
        public double PartX { get; set; }
        public double PartY { get; set; }
        public double MachineX { get; set; }
        public double MachineY { get; set; }
        public bool IsMarked { get; set; }
        public double ResidualMm { get; set; }
    }
}
