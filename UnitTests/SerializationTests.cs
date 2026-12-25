using NUnit.Framework;
using ProtoBuf;
using System;
using System.Collections.Lockable;
using System.IO;

namespace UnitTests
{
    [TestFixture]
    public class SerializationTests
    {
        [Test]
        public void ProtobufCopyHasIndependentWriteProtection()
        {
            var original = new LockableList<string> { "Hello", "World", "!" };
            original.Lock();
            using (var stream = new MemoryStream())
            {
                Serializer.Serialize(stream, original);
                stream.Position = 0;

                var copy = Serializer.Deserialize<LockableList<string>>(stream);
                Assert.That(copy, Is.EqualTo(original));
                Assert.That(copy.IsLocked, Is.False);
                copy.Add("New");
                Assert.That(copy.Count, Is.EqualTo(4));
                Assert.That(original.Count, Is.EqualTo(3));
                Assert.Throws<InvalidOperationException>(() => original.Add("New"));
            }
        }
    }
}
