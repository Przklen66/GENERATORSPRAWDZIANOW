using Newtonsoft.Json;

namespace Generator_sprawdzianów.Services
{
    public static class ProjectCloner
    {
        private static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            TypeNameHandling = TypeNameHandling.All
        };

        public static T DeepClone<T>(T source)
        {
            if (source == null)
                return default;

            string json = JsonConvert.SerializeObject(source, Settings);
            return JsonConvert.DeserializeObject<T>(json, Settings);
        }
    }
}
