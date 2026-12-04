using System.Collections.Generic;
using NUnit.Framework;
using Zerks.Game;
using Zerks.Sim;

namespace Zerks.Tests
{
    /// <summary>
    /// Every plot of the map against the canyon (Patso, 04.12.2026: the seed vault stood in the Ice Hollow, "and more like
    /// it"): no street block reaches into the basin of the ice or up the foot of a wall, and no two plots share a block.
    /// </summary>
    public class MapTests
    {
        static readonly (int d, int s)[] ArkBlocks = { (0, -2), (-1, -1), (1, -1), (0, 0) };

        static IEnumerable<(string id, int d, int s)> Plots()
        {
            foreach (var b in Content.Buildings) yield return (b.Id, b.D, b.S);
            foreach (var p in Content.PatchPlots) yield return p;
        }

        /// <summary>The least IceR and the most Outside over the street block of a plot (16.2 m, sampled 9 × 9).</summary>
        static (float ice, float wall) Measure(CanyonShape shape, int d, int s)
        {
            float x0 = (s + d) / 2f * Content.Pitch, z0 = (s - d) / 2f * Content.Pitch, ice = 99, wall = -99;
            for (int i = 0; i <= 8; i++)
                for (int j = 0; j <= 8; j++)
                {
                    var (a, t) = Cm.AT(x0 - 8.1f + 16.2f * i / 8f, z0 - 8.1f + 16.2f * j / 8f);
                    ice = System.Math.Min(ice, CanyonShape.IceR(a, t));
                    wall = System.Math.Max(wall, shape.Outside(a, t));
                }
            return (ice, wall);
        }

        [Test]
        public void NoStreetBlockInTheIceOrTheWalls()
        {
            var shape = new CanyonShape(new Block[0]);
            var bad = new List<string>();
            foreach (var (id, d, s) in Plots())
            {
                var (ice, wall) = Measure(shape, d, s);
                // the clay pit is dug on the very bank of the ice (levels.md, level 13): the corner of its street may touch the basin
                float least = id == "claypit" ? 1.1f : 1.22f;
                if (ice < least) bad.Add($"{id} ({d}, {s}) reaches into the Ice Hollow: IceR {ice:0.00}");
                if (wall > -3) bad.Add($"{id} ({d}, {s}) reaches up the wall: Outside {wall:0.0} m");
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [Test]
        public void NoTwoPlotsOnOneBlock()
        {
            var seen = new Dictionary<(int, int), string>();
            foreach (var (d, s) in ArkBlocks) seen[(d, s)] = "the Ark";
            var bad = new List<string>();
            foreach (var (id, d, s) in Plots())
            {
                if (seen.TryGetValue((d, s), out var other)) bad.Add($"{id} and {other} on ({d}, {s})");
                else seen[(d, s)] = id;
                if ((d + s) % 2 != 0) bad.Add($"{id} ({d}, {s}) is off the grid of blocks");
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }
    }
}
