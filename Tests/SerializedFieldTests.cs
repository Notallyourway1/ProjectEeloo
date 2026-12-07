using System;
using System.Collections.Generic;

namespace ProjectEeloo.Tests
{
    // A module added to a part while the game runs does not get the empty lists Unity gives one that is
    // copied from the part's template. BDArmory's weapon manager creates six of its lists no other way, and
    // threw on every physics step without them.
    public static class SerializedFieldTests
    {
        // Stands for UnityEngine.SerializeField, which is recognised by its name.
        private sealed class SerializeField : Attribute { }

        private class Root
        {
            public List<int> FromTheRoot;
        }

        private class Middle : Root
        {
            public List<int> FromTheMiddle;
        }

        private sealed class Module : Middle
        {
#pragma warning disable 649, 414, 169
            public List<string> Targets;
            public int[] Weapons;
            [SerializeField] private List<int> marked;
            private List<int> hidden;
            [NonSerialized] public List<int> Skipped;
            public List<int> AlreadyThere = new List<int> { 7 };
            public string Team;
            public object Anything;
#pragma warning restore 649, 414, 169
            public List<int> Marked => marked;
            public List<int> Hidden => hidden;
        }

        public static void Filled_ListsAndArraysComeOutEmpty()
        {
            var module = new Module();
            EelooSerializedFields.FillEmpty(module, typeof(Root));
            Assert.True(module.Targets != null && module.Targets.Count == 0, "list");
            Assert.True(module.Weapons != null && module.Weapons.Length == 0, "array");
            Assert.True(module.Marked != null, "private field marked for saving");
            Assert.True(module.FromTheMiddle != null, "a parent class's field");
        }

        public static void Filled_OnlyWhatUnityWouldFill()
        {
            var module = new Module();
            List<int> before = module.AlreadyThere;
            EelooSerializedFields.FillEmpty(module, typeof(Root));
            Assert.True(module.AlreadyThere == before && before.Count == 1, "a value already there is kept");
            Assert.True(module.Hidden == null, "private fields are not Unity's");
            Assert.True(module.Skipped == null, "nor ones marked not to be saved");
            Assert.True(module.Team == null && module.Anything == null, "nor anything but lists and arrays");
            Assert.True(module.FromTheRoot == null, "stops at the class given");
        }

        public static void Filled_SaysHowMany() =>
            Assert.Equal(4, EelooSerializedFields.FillEmpty(new Module(), typeof(Root)), 0, "fields filled");
    }
}
