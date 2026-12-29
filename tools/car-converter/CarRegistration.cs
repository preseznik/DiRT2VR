using System.Data;
using System.Xml;
using System.Xml.Linq;
using DiRT2VR.CustomTracks;
using EgoEngineLibrary.Data;
using EgoEngineLibrary.Xml;

namespace DiRT2VR.CustomCars;

public static class CarRegistration
{
    static void RequireCodes(string code, string donor)
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(code, "^[a-z0-9]{3}$") || !System.Text.RegularExpressions.Regex.IsMatch(donor, "^[a-z0-9]{3}$") || code == donor)
            throw new IOException("Invalid car registration identity.");
    }
    public static byte[] Database(byte[] original) => Database(original, CarPack.Code, "prc");
    // An external pack's liveries: livery_00 is the donor's default row as for one livery, then <code>_01, <code>_02, ...
    public static byte[] Database(byte[] original, string code, string donorCode, int liveries = 1, ExternalSuit[]? suits = null)
    {
        RequireCodes(code, donorCode);
        if (liveries is < 1 or > ExternalPacks.MaximumLiveries) throw new IOException("Invalid car livery count.");
        if (suits is not null && suits.Length != liveries) throw new IOException("Invalid car driver suit count.");
        return WithDatabase(original, (input, schema, output) =>
        {
            var before = new DatabaseFile(input, schema); var db = new DatabaseFile(input, schema);
            if (db.Tables["vehicle"]!.Rows.Cast<DataRow>().Any(r => (string)r["file_string"] == code)) throw new IOException("The database already contains " + code + ". Restore original files before launching.");
            DataRow One(string table, string column, object value) => db.Tables[table]!.Rows.Cast<DataRow>().Single(r => Equals(r[column], value));
            DataRow Clone(string table, DataRow donor)
            {
                var rows = db.Tables[table]!; var row = rows.NewRow(); row.ItemArray = (object[])donor.ItemArray.Clone();
                row["id"] = checked(rows.Rows.Cast<DataRow>().Max(r => (int)r["id"]) + 1); rows.Rows.Add(row); return row;
            }
            // Some stock codes share a special-event variant. Register from the
            // ordinary handling record, with a stable ID order for equal variants.
            var donor = db.Tables["vehicle"]!.Rows.Cast<DataRow>().Where(r => (string)r["file_string"] == donorCode)
                .OrderBy(r => (bool)r["use_alternative_handling_files"] ? 1 : 0).ThenBy(r => (int)r["id"]).FirstOrDefault()
                ?? throw new IOException("The declared donor car is absent from this database.");
            var model = Clone("vehicle_model", One("vehicle_model", "id", donor["vehicle_model_id"])); model["all_vehicles_achievement"] = false;
            var interior = Clone("vehicle_interior", One("vehicle_interior", "id", donor["vehicle_interior_id"])); interior["file_string"] = code;
            var car = Clone("vehicle", donor);
            car["file_string"] = code; car["vehicle_model_id"] = model["id"]; car["vehicle_interior_id"] = interior["id"];
            car["count_towards_achievement"] = false; car["purchasable"] = false; car["livery_image_to_use"] = code + "_00";
            var template = db.Tables["vehicle_livery"]!.Rows.Cast<DataRow>().Where(r => Equals(r["vehicle_id"], donor["id"]) && (bool)r["is_default_livery"]).OrderBy(r => (string)r["file_string"] == donorCode + "_00" ? 0 : 1).ThenBy(r => (int)r["id"]).FirstOrDefault() ?? throw new IOException("Donor car has no default livery.");
            for (int number = 0; number < liveries; number++)
            {
                var livery = Clone("vehicle_livery", template);
                livery["vehicle_id"] = car["id"]; livery["file_string"] = code + "_" + number.ToString("00", System.Globalization.CultureInfo.InvariantCulture); livery["always_allow_online"] = false;
                if (suits?[number] is { } colours)
                {
                    var suit = Clone("driver_suit", One("driver_suit", "id", template["driver_suit_id"])); suit["name"] = livery["file_string"];
                    foreach (var (column, values) in new[] { ("tint", colours.Suit), ("helm_tint", colours.Helmet) })
                        for (int i = 0; i < values?.Length; i++) suit[column + (i + 1)] = string.Join(",", Convert.FromHexString(values[i][1..]));
                    livery["driver_suit_id"] = suit["id"];
                }
                if (number > 0) { livery["is_default_livery"] = false; livery["order_index"] = checked((int)template["order_index"] + number); }
            }
            foreach (var old in db.Tables["vehicle_attribute"]!.Rows.Cast<DataRow>().Where(r => Equals(r["vehicle_id"], donor["id"])).ToArray())
            {
                var row = Clone("vehicle_attribute", old); row["vehicle_id"] = car["id"];
                row["filename"] = ((string)row["filename"]).Replace(donorCode, code, StringComparison.Ordinal);
            }
            using (var stream = File.Create(output)) db.Write(stream);
            var saved = new DatabaseFile(output, schema);
            foreach (DataTable table in db.Tables)
            {
                var actual = saved.Tables[table.TableName]!;
                if (actual.Rows.Count != table.Rows.Count) throw new IOException("Car database roundtrip row count failed.");
                for (int i = 0; i < table.Rows.Count; i++)
                    if (!actual.Rows[i].ItemArray.SequenceEqual(table.Rows[i].ItemArray)) throw new IOException("Car database roundtrip failed.");
                var old = before.Tables[table.TableName]!;
                for (int i = 0; i < old.Rows.Count; i++)
                    if (!actual.Rows[i].ItemArray.SequenceEqual(old.Rows[i].ItemArray)) throw new IOException("Car conversion changed an existing database row.");
            }
            return File.ReadAllBytes(output);
        });
    }
    // The id the session database gave the livery <code>_<kk> of the registered car <code>: the DLL puts the player's choice on by id.
    public static int LiveryId(byte[] database, string code, string livery)
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(code, "^[a-z0-9]{3}$") || !System.Text.RegularExpressions.Regex.IsMatch(livery, "^" + code + "_[0-9]{2}$"))
            throw new IOException("Invalid car livery identity.");
        return WithDatabase(database, (input, schema, _) =>
        {
            var db = new DatabaseFile(input, schema);
            var car = db.Tables["vehicle"]!.Rows.Cast<DataRow>().Where(r => (string)r["file_string"] == code).ToArray();
            var rows = car.Length == 1 ? db.Tables["vehicle_livery"]!.Rows.Cast<DataRow>().Where(r => (string)r["file_string"] == livery && Equals(r["vehicle_id"], car[0]["id"])).ToArray() : [];
            return rows.Length == 1 ? (int)rows[0]["id"] : throw new IOException("The " + livery + " livery is missing from the session's game database.");
        });
    }
    // EGO's database reader requires filenames. Keep its temporary inputs private.
    static T WithDatabase<T>(byte[] original, Func<string, string, string, T> work)
    {
        string folder = Path.Combine(Path.GetTempPath(), "DiRT2VR-car-db-" + Guid.NewGuid().ToString("N"));
        SafeFiles.NoLinks(folder); Directory.CreateDirectory(folder);
        string input = Path.Combine(folder, "source.bin"), schema = Path.Combine(folder, "schema.xml"), output = Path.Combine(folder, "result.bin");
        try
        {
            File.WriteAllBytes(input, original);
            using (var resource = typeof(CarRegistration).Assembly.GetManifestResourceStream("car-schemaDirt2.xml")!)
            using (var target = File.Create(schema)) resource.CopyTo(target);
            return work(input, schema, output);
        }
        finally { foreach (var path in new[] { input, schema, output }) if (File.Exists(path)) SafeFiles.DeleteOwned(path); Directory.Delete(folder); }
    }
    public static byte[] Shared(string path, byte[] original) => Shared(path, original, CarPack.Code, "prc", true);
    public static byte[] Shared(string path, byte[] original, string code, string donorCode, bool ferrariAudio = false, ExternalCarAudio? audio = null)
    {
        if (ferrariAudio && audio is not null) throw new IOException("One car audio source only.");
        RequireCodes(code, donorCode);
        if (path == "database/database.bin") return Database(original, code, donorCode);
        if (path == "cars/class_mappings.xml")
        {
            using var input = new MemoryStream(original, false); var document = XDocument.Load(input);
            var mappings = document.Root!.Element("class_mappings")!;
            if (mappings.Elements("mapping").Any(m => (string?)m.Attribute("car") == code)) throw new IOException(code + " mapping already exists.");
            var donor = mappings.Elements("mapping").Single(m => (string?)m.Attribute("car") == donorCode);
            mappings.Add(new XElement("mapping", new XAttribute("car", code), new XAttribute("class", (string)donor.Attribute("class")!)));
            using var output = new MemoryStream(); document.Save(output); return output.ToArray();
        }
        using var stream = new MemoryStream(original, false); var binary = new XmlFile(stream); var xml = binary.Document;
        if (path == "audio/dictionaries.bin")
        {
            if (!ferrariAudio && audio is null) return original; // External cars without own audio reuse the installed donor audio.
            string folder = ferrariAudio ? "audio/dictionaries/d2vr_f04/" : ExternalPacks.CarAudioFolder(code) + "/";
            var dictionaries = xml.SelectSingleNode("/Dictionaries") ?? throw new IOException("Missing native dictionaries.");
            if (dictionaries.SelectSingleNode($"Dictionary[@path='{folder}']") is not null) throw new IOException(code + " dictionary already exists.");
            var item = xml.CreateElement("Dictionary"); item.SetAttribute("path", folder); dictionaries.AppendChild(item);
        }
        else if (path is "audio/carsetup.bin" or "audio/carsetup_ai.bin")
        {
            var cars = xml.SelectSingleNode("/CarSetup/Cars") ?? throw new IOException("Missing native audio cars.");
            bool ai = path.EndsWith("_ai.bin", StringComparison.Ordinal); string audioCode = code + (ai ? "_ai" : "");
            if (cars.SelectSingleNode($"Car[@name='{audioCode}']") is not null) throw new IOException(code + " audio already exists.");
            var car = (XmlElement)(cars.SelectSingleNode($"Car[@name='{donorCode}{(ai ? "_ai" : "")}']")?.CloneNode(true) ?? throw new IOException("Missing donor audio."));
            car.SetAttribute("name", audioCode);
            if (!ai && ferrariAudio)
            {
                car.SetAttribute("openCockpit", "true");
                ((XmlElement)car.SelectSingleNode("EngineIniFile")!).SetAttribute("value", CarPack.EngineIni);
                var engine = (XmlElement)car.SelectSingleNode("EngineBank")!; engine.SetAttribute("value", "eng_f04"); engine.SetAttribute("egoEngineSound", "0");
                engine.SetAttribute("throttleLength", "320000"); engine.SetAttribute("idleLength", "320000");
                var mechanical = (XmlElement)car.SelectSingleNode("SplitMech")!; mechanical.SetAttribute("Clunk", "mec_f04_shift"); mechanical.SetAttribute("Exhaust", "mec_f04_exh");
                var trims = (XmlElement)car.SelectSingleNode("VolumeTrims")!; trims.SetAttribute("engine", "0.75"); trims.SetAttribute("exhaust", "1.15"); trims.SetAttribute("WhineSpeedTrim", "-7.5"); trims.SetAttribute("WhineRPMTrim", "-8.5");
            }
            if (!ai && audio is not null)
            {
                // The pack's ramp engine (as the F2004's), replacing the donor's EGO engine bank.
                ((XmlElement)car.SelectSingleNode("EngineIniFile")!).SetAttribute("value", ExternalPacks.CarEngineIni(code));
                var engine = (XmlElement)car.SelectSingleNode("EngineBank")!; engine.SetAttribute("value", audio.Bank); engine.SetAttribute("egoEngineSound", "0");
                string length = audio.Samples.ToString(System.Globalization.CultureInfo.InvariantCulture);
                engine.SetAttribute("throttleLength", length); engine.SetAttribute("idleLength", length);
                if (!audio.Turbo)
                    foreach (string name in new[] { "Turbo/HissVol", "Turbo/SpindleVol" })
                        if (car.SelectSingleNode(name) is XmlElement volume) { volume.SetAttribute("min", "-48"); volume.SetAttribute("max", "-48"); }
            }
            cars.AppendChild(car);
        }
        else throw new IOException("Unsupported custom-car shared target.");
        using var result = new MemoryStream(); binary.Write(result, binary.Type);
        using var checkInput = new MemoryStream(result.ToArray(), false); var check = new XmlFile(checkInput);
        if (xml.DocumentElement!.OuterXml != check.Document.DocumentElement!.OuterXml) throw new IOException("Car audio readback failed.");
        return result.ToArray();
    }
}
