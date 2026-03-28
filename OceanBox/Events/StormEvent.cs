using System;

namespace OceanBox.Events
{
    /// <summary>
    /// Data class representing an active ocean storm.
    /// Storms move across the ocean, damage ships, and interact with the NPZD ecosystem.
    /// </summary>
    public class StormEvent
    {
        public int CenterX { get; set; }
        public int CenterY { get; set; }
        public int Radius { get; set; }
        public float Intensity { get; set; }
        public int DirectionX { get; set; }
        public int DirectionY { get; set; }
        public int TicksRemaining { get; set; }
        public int Age { get; set; }

        public StormEvent(int x, int y, float intensity, int dirX, int dirY, int duration)
        {
            CenterX = x;
            CenterY = y;
            Intensity = intensity;
            Radius = Math.Max(5, (int)(intensity * 10));
            DirectionX = dirX;
            DirectionY = dirY;
            TicksRemaining = duration;
        }

        public bool IsExpired => TicksRemaining <= 0;
    }
}
