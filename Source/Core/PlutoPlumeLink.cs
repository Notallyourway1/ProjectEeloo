using System;
using System.Reflection;

namespace ProjectPluto
{
    // Keeps one value of another mod's effect (a Waterfall plume controller) in step with the plugin.
    // The value already there is checked on every call rather than remembered, because the other mod
    // can rebuild its controllers (back to 0) at any time, and it is not ready until that mod has set
    // itself up. An error from the other mod switches the link off instead of reaching the caller.
    public sealed class PlutoPlumeLink
    {
        public enum Outcome { Sent, Unchanged, NotReady, GaveUp, Failed, Off }

        // Calls (physics frames, about 10 s) to wait for the controller before deciding it is missing.
        public const int GiveUpCalls = 500;

        private readonly string controller;
        private readonly Func<string, float[]> getValues;
        private readonly Action<string, float> setValue;
        private int waited;

        public PlutoPlumeLink(string controller, Func<string, float[]> getValues, Action<string, float> setValue)
        {
            this.controller = controller;
            this.getValues = getValues;
            this.setValue = setValue;
        }

        public bool IsOff { get; private set; }
        public Exception Error { get; private set; }

        // How to read a controller's values from a Waterfall module; null if this version offers no way
        // the plugin knows. Up to 0.9 the module hands them out (GetControllerValues); 0.11 removed that,
        // and the controller is found first (FindController) and then asked (Get).
        public static Func<string, float[]> Reader(object module)
        {
            const BindingFlags Public = BindingFlags.Public | BindingFlags.Instance;
            Type type = module.GetType();
            var named = new[] { typeof(string) };

            MethodInfo direct = type.GetMethod("GetControllerValues", Public, null, named, null);
            if (direct != null && direct.ReturnType == typeof(float[]))
                return (Func<string, float[]>)Delegate.CreateDelegate(typeof(Func<string, float[]>), module, direct);

            MethodInfo find = type.GetMethod("FindController", Public, null, named, null);
            MethodInfo get = find?.ReturnType.GetMethod("Get", Public, null, Type.EmptyTypes, null);
            if (get == null || get.ReturnType != typeof(float[]))
                return null;
            // Reused, as this is read every physics step.
            var arguments = new object[1];
            return name =>
            {
                arguments[0] = name;
                object found = find.Invoke(module, arguments);
                return found != null ? (float[])get.Invoke(found, null) : null;
            };
        }

        public Outcome Push(float value)
        {
            if (IsOff)
                return Outcome.Off;
            if (float.IsNaN(value))
                value = 0f;
            try
            {
                float[] current = getValues(controller);
                if (current == null || current.Length == 0)
                {
                    if (++waited < GiveUpCalls)
                        return Outcome.NotReady;
                    IsOff = true;
                    return Outcome.GaveUp;
                }
                waited = 0;
                if (current[0] == value)
                    return Outcome.Unchanged;
                setValue(controller, value);
                return Outcome.Sent;
            }
            catch (Exception e)
            {
                IsOff = true;
                Error = e;
                return Outcome.Failed;
            }
        }
    }
}
