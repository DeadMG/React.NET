using NUnit.Framework;
using React.Box.ComponentContext;
using System;

namespace React.Box.UnitTests
{
    public class TypedComponentContextTests
    {
        private interface IService
        {
        }

        private class Service : IService
        {
        }

        private readonly TypedComponentContext context = new TypedComponentContext();

        [Test]
        public void EachValueIsFoundByItsType()
        {
            var service = new Service();

            context.Add(service).Add("text");

            Assert.That(context.Get<Service>(), Is.SameAs(service));
            Assert.That(context.Get<string>(), Is.EqualTo("text"));
        }

        [Test]
        public void TryGetFindsAValueByItsType()
        {
            context.Add("text");

            Assert.That(context.TryGet<string>(out var text), Is.True);
            Assert.That(text, Is.EqualTo("text"));
        }

        [Test]
        public void GetThrowsForAMissingType()
        {
            Assert.Throws<InvalidOperationException>(() => context.Get<string>());
        }

        [Test]
        public void TryGetReturnsTheDefaultForAMissingType()
        {
            Assert.That(context.TryGet<int>(out var number), Is.False);
            Assert.That(number, Is.EqualTo(0));
        }

        [Test]
        public void ValuesAreFoundOnlyByTheTypeTheyWereAddedAs()
        {
            var service = new Service();

            context.Add<IService>(service);

            Assert.That(context.Get<IService>(), Is.SameAs(service));
            Assert.That(context.TryGet<Service>(out _), Is.False);
        }

        [Test]
        public void AllImplementingFindsValuesWhateverTypeTheyWereAddedAs()
        {
            var service = new Service();

            context.Add<object>(service).Add("text");

            Assert.That(context.AllImplementing<IService>(), Is.EqualTo(new[] { service }));
            Assert.That(context.AllImplementing<Uri>(), Is.Empty);
        }

        [Test]
        public void ATypeCanOnlyBeAddedOnce()
        {
            context.Add("first");

            Assert.Throws<ArgumentException>(() => context.Add("second"));
            Assert.That(context.Get<string>(), Is.EqualTo("first"));
        }
    }
}
