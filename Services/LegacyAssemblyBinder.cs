using Newtonsoft.Json.Serialization;
using System;

namespace Generator_sprawdzianów.Services
{
    public class LegacyAssemblyBinder : ISerializationBinder
    {
        public Type BindToType(string assemblyName, string typeName)
        {
            // ⭐ Jeśli JSON wskazuje na stare assembly
            if (assemblyName.Contains("Generator_sprawdzianów"))
            {
                // użyj aktualnego assembly projektu
                assemblyName = typeof(LegacyAssemblyBinder).Assembly.FullName;
            }

            // ⭐ Jeśli JSON wskazuje na System.ObjectModel (ObservableCollection)
            if (assemblyName.Contains("System.ObjectModel"))
            {
                // zostaw bez zmian — to jest OK
            }

            return Type.GetType($"{typeName}, {assemblyName}");
        }

        public void BindToName(Type serializedType, out string assemblyName, out string typeName)
        {
            assemblyName = serializedType.Assembly.FullName;
            typeName = serializedType.FullName;
        }
    }
}
