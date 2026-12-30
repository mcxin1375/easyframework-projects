#nullable enable annotations
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json.Linq;
namespace Game.Data
{
    public sealed class TableLevel
    {
        public readonly Level[] Items;
        private readonly Dictionary<int, Level> index;
        public TableLevel(Level[] items)
        {
            Items = items;
            index = items.ToDictionary(item => item.Id);
        }
        public Level? Get(int Id) => index.GetValueOrDefault(Id);
    }
    public sealed class TableTemplate
    {
        public readonly Template[] Items;
        private readonly Dictionary<int, Template> index;
        public TableTemplate(Template[] items)
        {
            Items = items;
            index = items.ToDictionary(item => item.Id);
        }
        public Template? Get(int Id) => index.GetValueOrDefault(Id);
    }

    public sealed class TableLoader
    {
        public readonly TableLevel Level;
        public readonly TableTemplate Template;
        private TableLoader(TableLevel Level, TableTemplate Template)
        {
            this.Level = Level;
            this.Template = Template;
        }
        public static TableLoader LoadFromText(string text) { var root = JObject.Parse(text.TrimStart('\uFEFF')); return new(new TableLevel(root["LevelItems"]?.ToObject<Level[]>() ?? Array.Empty<Level>()), new TableTemplate(root["TemplateItems"]?.ToObject<Template[]>() ?? Array.Empty<Template>())); }
        public static TableLoader LoadFromFile(string file) { var payload = File.ReadAllBytes(file); if (payload.Length >= 9 && Encoding.ASCII.GetString(payload, 0, 9) == "EASYEXCEL") { using var stream = new MemoryStream(payload); using var reader = new BinaryReader(stream); reader.ReadBytes(9); if (reader.ReadInt32() != 1 || reader.ReadInt32() != 2) throw new InvalidDataException("Unsupported binary format."); var length = reader.ReadInt32(); if (length < 0 || length > reader.BaseStream.Length - reader.BaseStream.Position) throw new InvalidDataException("Invalid payload length."); return LoadFromText(Encoding.UTF8.GetString(reader.ReadBytes(length))); } return LoadFromText(Encoding.UTF8.GetString(payload)); }
    }
}