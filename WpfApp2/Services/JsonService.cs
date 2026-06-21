using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using WpfApp2.Models;


namespace WpfApp2.Services
{
    public static class JsonService
    {
        public static void Save<T>(string file, T data)
        {
            var json = JsonSerializer.Serialize(data,
                new JsonSerializerOptions
                {
                    WriteIndented = true
                });

            File.WriteAllText(file, json);
        }

        public static T Load<T>(string file)
        {
            if (!File.Exists(file))
                return default;

            string json = File.ReadAllText(file);

            return JsonSerializer.Deserialize<T>(json);
        }
    }
}
