using System;
using System.Collections;
using System.Collections.Generic;
using Mapping_Tools.Classes.SystemTools;
using Newtonsoft.Json;

namespace Mapping_Tools.Classes.JsonConverters {
    public class TypeKeyedDictionaryConverter : JsonConverter {
        public override bool CanWrite => false;

        public override bool CanConvert(Type objectType) {
            return objectType.IsGenericType &&
                   objectType.GetGenericTypeDefinition() == typeof(Dictionary<,>) &&
                   objectType.GetGenericArguments()[0] == typeof(Type);
        }

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer) {
            throw new NotSupportedException();
        }

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer) {
            if (reader.TokenType == JsonToken.Null) {
                return null;
            }

            var valueType = objectType.GetGenericArguments()[1];
            var dictionary = (IDictionary) (existingValue ?? Activator.CreateInstance(objectType));

            while (reader.Read()) {
                switch (reader.TokenType) {
                    case JsonToken.PropertyName:
                        var name = (string) reader.Value;
                        reader.Read();

                        if (name == "$type") {
                            continue;
                        }

                        var key = ProjectManager.ResolveType(name);
                        var value = serializer.Deserialize(reader, valueType);

                        if (key != null) {
                            dictionary[key] = value;
                        }
                        break;
                    case JsonToken.EndObject:
                        return dictionary;
                }
            }

            return dictionary;
        }
    }
}
