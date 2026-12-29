using NUnit.Framework;

// Gives every test its own fixture instance, so that tests can't share state through fields.
[assembly: FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
