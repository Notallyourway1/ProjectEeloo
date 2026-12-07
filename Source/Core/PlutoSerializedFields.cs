using System;
using System.Collections.Generic;
using System.Reflection;

namespace ProjectEeloo
{
    // Unity gives a component copied from a template an empty list or array for every one it would save,
    // and code counts on it. A component added while the game runs gets none: this does what Unity would.
    public static class EelooSerializedFields
    {
        // Fills the empty list and array fields of target's class and its parents, up to but not including
        // stopAt. Returns how many were filled.
        public static int FillEmpty(object target, Type stopAt)
        {
            const BindingFlags Own = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
                | BindingFlags.DeclaredOnly;
            int filled = 0;
            for (Type type = target.GetType(); type != null && type != stopAt; type = type.BaseType)
            {
                foreach (FieldInfo field in type.GetFields(Own))
                {
                    if (!Saved(field) || field.GetValue(target) != null)
                        continue;
                    Type kind = field.FieldType;
                    if (kind.IsArray && kind.GetArrayRank() == 1)
                        field.SetValue(target, Array.CreateInstance(kind.GetElementType(), 0));
                    else if (kind.IsGenericType && kind.GetGenericTypeDefinition() == typeof(List<>))
                        field.SetValue(target, Activator.CreateInstance(kind));
                    else
                        continue;
                    filled++;
                }
            }
            return filled;
        }

        // Unity saves public fields, and others marked SerializeField, unless marked NonSerialized.
        private static bool Saved(FieldInfo field)
        {
            if (field.IsNotSerialized)
                return false;
            if (field.IsPublic)
                return true;
            foreach (object attribute in field.GetCustomAttributes(false))
            {
                if (attribute.GetType().Name == "SerializeField")
                    return true;
            }
            return false;
        }
    }
}
