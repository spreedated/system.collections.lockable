using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Collections.Lockable;

namespace UnitTests
{
    [TestFixture]
    public class LDictTests
    {
        [Test]
        public void LockedDictionaryProtectsEntriesAndKeepsViewsLive()
        {
            var dict = new LockableDictionary<string, int>(StringComparer.OrdinalIgnoreCase) { ["One"] = 1 };
            IDictionary<string, int> api = dict;
            ICollection<KeyValuePair<string, int>> entries = dict;
            var keys = dict.Keys;
            var values = api.Values;
            dict.Lock();

            Assert.That(dict, Is.Not.InstanceOf<Dictionary<string, int>>());
            Assert.That(api.IsReadOnly, Is.True);
            Assert.Throws<InvalidOperationException>(() => dict["One"] = 2);
            Assert.Throws<InvalidOperationException>(() => api["Two"] = 2);
            Assert.Throws<InvalidOperationException>(() => api.Add("Two", 2));
            Assert.Throws<InvalidOperationException>(() => dict.TryAdd("Two", 2));
            Assert.Throws<InvalidOperationException>(() => entries.Add(new("Two", 2)));
            Assert.Throws<InvalidOperationException>(() => entries.Remove(new("One", 1)));
            Assert.Throws<InvalidOperationException>(() => api.Remove("One"));
            Assert.Throws<InvalidOperationException>(() => dict.Remove("One", out _));
            Assert.Throws<InvalidOperationException>(() => dict.Clear());
            Assert.Throws<InvalidOperationException>(() => dict.EnsureCapacity(20));
            Assert.Throws<InvalidOperationException>(() => dict.TrimExcess());
            Assert.Throws<InvalidOperationException>(() => dict.TrimExcess(3));
            Assert.Throws<NotSupportedException>(() => keys.Remove("One"));
            Assert.Throws<NotSupportedException>(() => values.Clear());
            Assert.That(dict.TryGetValue("ONE", out int value), Is.True);
            Assert.That(value, Is.EqualTo(1));
            Assert.That(dict.Count, Is.EqualTo(1));

            dict.Unlock("Edit");
            api["one"] = 4;
            Assert.That(values, Is.EqualTo(new[] { 4 }));
            Assert.That(dict.Remove("ONE", out value), Is.True);
            Assert.That(value, Is.EqualTo(4));
            Assert.That(keys, Is.Empty);
        }
    }
}
