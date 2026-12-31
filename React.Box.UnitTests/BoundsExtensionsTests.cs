using NUnit.Framework;
using React.Box.Elements;
using React.Core;
using static React.Core.Mocks.Rendering;

namespace React.Box.UnitTests
{
    public class BoundsExtensionsTests
    {
        [TestCase(50, 50, true)]
        [TestCase(11, 21, true)]
        [TestCase(109, 219, true)]
        [TestCase(9, 50, false)]
        [TestCase(111, 50, false)]
        [TestCase(50, 19, false)]
        [TestCase(50, 221, false)]
        public void IsInBoundsChecksBothAxes(int x, int y, bool expected)
        {
            Assert.That(new Bounds(10, 20, 100, 200).IsInBounds(x, y), Is.EqualTo(expected));
        }

        [Test]
        public void RemainingRemovesOccupiedWidthHorizontally()
        {
            AssertBounds(new Bounds(10, 20, 100, 200).Remaining(LineDirection.Horizontal, new Bounds(10, 20, 30, 40)), 40, 20, 70, 200);
        }

        [Test]
        public void RemainingRemovesOccupiedHeightVertically()
        {
            AssertBounds(new Bounds(10, 20, 100, 200).Remaining(LineDirection.Vertical, new Bounds(10, 20, 30, 40)), 10, 60, 100, 160);
        }

        [Test]
        public void SumAddsWidthsAndTakesTallestHorizontally()
        {
            var occupied = new[] { new Bounds(0, 0, 30, 40), new Bounds(0, 0, 5, 60) };

            AssertBounds(new Bounds(10, 20, 100, 200).Sum(LineDirection.Horizontal, occupied), 10, 20, 35, 60);
        }

        [Test]
        public void SumAddsHeightsAndTakesWidestVertically()
        {
            var occupied = new[] { new Bounds(0, 0, 30, 40), new Bounds(0, 0, 5, 60) };

            AssertBounds(new Bounds(10, 20, 100, 200).Sum(LineDirection.Vertical, occupied), 10, 20, 30, 100);
        }
    }
}
