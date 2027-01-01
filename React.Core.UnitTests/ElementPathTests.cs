using NUnit.Framework;
using System;

namespace React.Core.UnitTests
{
    public class ElementPathTests
    {
        private static ElementPath Path(params string[] segments) => new ElementPath(segments);

        [Test]
        public void TheBuilderListsSegmentsFromTheRootDown()
        {
            var builder = new ElementPathBuilder();

            var nested = builder.With("a", () => builder.With("b", () => builder.Materialise()));

            Assert.That(nested.Path, Is.EqualTo(new[] { "a", "b" }));
            Assert.That(builder.Materialise().Path, Is.Empty);
        }

        [Test]
        public void TheBuilderLeavesASegmentEvenIfTheActionFails()
        {
            var builder = new ElementPathBuilder();

            Assert.Throws<FormatException>(() => builder.With("a", () => throw new FormatException()));

            Assert.That(builder.Materialise().Path, Is.Empty);
        }

        [Test]
        public void PathsWithTheSameSegmentsAreEqual()
        {
            Assert.That(Path("a", "b") == Path("a", "b"), Is.True);
            Assert.That(Path("a", "b").GetHashCode(), Is.EqualTo(Path("a", "b").GetHashCode()));
            Assert.That(Path("a", "b") != Path("b", "a"), Is.True);
            Assert.That(Path("a") == null, Is.False);
            Assert.That((ElementPath?)null == null, Is.True);
        }

        [TestCase("", true)]
        [TestCase("a", true)]
        [TestCase("a/b", true)]
        [TestCase("b", false)]
        [TestCase("a/c", false)]
        [TestCase("a/b/c", false)]
        public void APathIsAPrefixOfItselfAndEverythingBelowIt(string path, bool expected)
        {
            Assert.That(Path(path.Split('/', StringSplitOptions.RemoveEmptyEntries)).IsPrefixOf(Path("a", "b")), Is.EqualTo(expected));
        }

        [Test]
        public void APathIsNotAPrefixOfNoPath()
        {
            Assert.That(Path().IsPrefixOf(null), Is.False);
            Assert.That(Path("a").IsPrefixOf(null), Is.False);
        }

        [Test]
        public void EndsWithComparesTheLastSegment()
        {
            Assert.That(Path("a", "b").EndsWith("b"), Is.True);
            Assert.That(Path("a", "b").EndsWith("a"), Is.False);
            Assert.That(Path().EndsWith("a"), Is.False);
        }
    }
}
