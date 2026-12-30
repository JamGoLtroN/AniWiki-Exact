// Deliberately small managed stand-ins for offline tests. No game files or engine.
// The Harmony assembly is the actual one from the local BepInEx installation.
using TMPro;
using UnityEngine;
using System.Runtime.CompilerServices;

namespace BepInEx
{
    internal sealed class BepInPlugin : Attribute
    {
        public BepInPlugin(string id, string name, string version) { }
    }
}

namespace BepInEx.Logging
{
    public sealed class ManualLogSource
    {
        public readonly List<string> Lines = new();
        public void LogInfo(string msg) => Lines.Add(msg);
        public void LogWarning(string msg) => Lines.Add("WARNING " + msg);
    }
}

namespace BepInEx.Unity.IL2CPP
{
    public abstract class BasePlugin
    {
        public Logging.ManualLogSource Log { get; } = new();
        public abstract void Load();
        public abstract bool Unload();
    }
}

namespace UnityEngine
{
    static class Application { public const string version = "simulation"; }
    class Node
    {
        private static int next;
        public IntPtr Pointer { get; } = new(++next);
    }
    class Transform : Node
    {
        public Transform? parent;
        public Transform gameObject => this;
        public bool activeSelf = true;
        public List<TextMeshProUGUI> Captions = new();
        public T[] GetComponentsInChildren<T>(bool includeInactive) => Captions.OfType<T>().ToArray();
        public TextMeshProUGUI Label(string original)
        {
            var t = new TextMeshProUGUI { text = original, transform = new() { parent = this } };
            Captions.Add(t);
            return t;
        }
    }
    record struct Rect(float width, float height);
    record struct Color(float r, float g, float b, float a);
    struct Vector4 { public float x, y, z, w; public Vector4(float a,float b,float c,float d){x=a;y=b;z=c;w=d;} }
    class RectTransform : Transform
    {
        public Rect rect = new(234, 48);
        public readonly List<Transform> Children = new();
        public int childCount => Children.Count;
        public Transform GetChild(int i) => Children[i];
        public Transform Append()
        {
            var t = new Transform { parent = this };
            Children.Add(t);
            return t;
        }
    }
}

namespace TMPro
{
    enum VerticalAlignmentOptions { Middle, Top, Bottom }
    enum TextAlignmentOptions { Center, Top }
    class TextMeshProUGUI
    {
        public RectTransform rectTransform = new();
        public Vector4 margin = new(0,0,0,0);
        public VerticalAlignmentOptions verticalAlignment = VerticalAlignmentOptions.Middle;
        public TextAlignmentOptions alignment = TextAlignmentOptions.Center;
        public Transform transform = new();
        public Transform gameObject => transform;
        public bool enabled = true, enableAutoSizing = false, enableWordWrapping = false;
        public string text = "";
        public Color color = new(1,1,1,1);
        public float fontSize = 24, fontSizeMin = 10, fontSizeMax = 32;
    }
}

class EvolutionSection : Node
{
    public int KnowledgeLevelTarget;
    public RectTransform ArrowSection1 = new(), ArrowSection2 = new();
    public Action<FormData>? Graph;
    [MethodImpl(MethodImplOptions.NoInlining)]
    public void BuildGraph(FormData entry) => Graph?.Invoke(entry);
    public RectTransform Container = new();
    public TextMeshProUGUI Placeholder = new() { transform = new() { activeSelf = false } };
    public Action<RectTransform,RectTransform>? Draw;
    [MethodImpl(MethodImplOptions.NoInlining)]
    public void CreateEvolutionsForData(FormData form, RectTransform arrows, RectTransform bodies) =>
        Draw?.Invoke(arrows, bodies);
}
class FormData : Node
{
    public string _guid = Guid.NewGuid().ToString();
    public string FormName = "same name";
    public FormData ParentData => this;
    public bool PrivateName;
    public string Species = "example", SpeciesID = "SPECIES_ID";
    public string LocalizedSpecies => PrivateName ? throw new Exception("hidden form read") : Species;
    private EmoTypes emotion;
    public EmoTypes Type1 { get => PrivateName ? throw new Exception("hidden type read") : emotion; set => emotion = value; }
    public List<EvolutionMethod> Evolutions = new();
}
class EvolutionMethod
{
    public FormData? EvolutionTarget = new();
    public Type GetIl2CppType() => GetType();
    public T Cast<T>() where T : class => (this as T)!;
    public virtual Dictionary<string,object> GetTrackedEvolutionParameters() => new();
}
class EvolveByLevel : EvolutionMethod { public int Level; }
class EvolveByLevelKinedge : EvolveByLevel { }
class EvolveByLevelWithParameters : EvolutionMethod
{
    public int Level;
    public bool EvolveByDay, EvolveByNight, EvolveByWeather, EvolveByHiddenType, EvolveByArea;
    public Weathers RequiredWeather;
    public EleTypes RequiredHiddenType;
    public MapGUIDReference? RequiredArea;
}
class EvolveByLevelQuidvil : EvolveByLevelWithParameters { }
class EvolveByLevelMinube : EvolveByLevelWithParameters { public List<FormGUIDReference>? RequiredForms = new(); }
class EvolveByItem : EvolutionMethod { public int Level; public ItemReference? Item; }
class EvolveByItemToypette : EvolveByItem { public List<FormGUIDReference>? RequiredForms = new(); }
class EvolveByTraitUsage : EvolutionMethod
{
    public int RequiredUsageCount;
    public Dictionary<string,object> Keys = new() { ["uses"] = 0 };
    public int Reads;
    public bool Fail;
    public override Dictionary<string,object> GetTrackedEvolutionParameters()
    {
        Reads++;
        if (Fail) throw new InvalidOperationException();
        return Keys;
    }
}
class EvolveChompuff : EvolutionMethod
{
    public int RequiredAnimonCaught;
    public override Dictionary<string,object> GetTrackedEvolutionParameters() => new(){["catches"]=0};
}
record FormGUIDReference(string FormGUID);
class EvolveByCimitrickDefeated : EvolutionMethod
{
    public int RequiredDefeatCount;
    public FormGUIDReference? RequiredDefeat;
    public int Reads;
    public override Dictionary<string,object> GetTrackedEvolutionParameters()
    {
        ++Reads;
        return new(){["defeats"]=0};
    }
}
class EvolveByCimitrickFusion : EvolutionMethod
{
    public List<Partner>? RequiredMaterials = new();
}
class FormCatalog : Dictionary<string,FormData>
{
    public int Reads;
    public int ListReads;
    public bool Fail;
    public List<FormData> Loaded = new();
    public List<FormData> Collection
    {
        get { ++ListReads; return Fail ? throw new InvalidOperationException("private details") : Loaded; }
    }
    public FormData? GetDataByGUID(string key) { Reads++; return this.GetValueOrDefault(key); }
}
class EvolveChagmaLuck : EvolutionMethod
{
    public int RequiredHitCount;
    public override Dictionary<string,object> GetTrackedEvolutionParameters() => new(){["a"]=0,["b"]=0};
}
record Partner(string AnimonGUID);
class EvolveByLevelPinchop : EvolveByLevel { public Partner? Animon; }
record AnimonData(string _guid, string LocalizedSpecies, string SpeciesID);
class SpeciesCatalog : Dictionary<string,AnimonData>
{
    public int Reads;
    public AnimonData? GetDataByGUID(string key) { Reads++; return this.GetValueOrDefault(key); }
}
record ItemReference(string ItemGUID);
record MapGUIDReference(string MapGUID);
record ItemData;
record Resource(string NameID, string LocalizedName, string LocalizedMapName, string _guid="") : ItemData;
class Catalog : Dictionary<string,Resource>
{
    public Resource? GetDataByGUID(string key) => this.GetValueOrDefault(key);
}
static class GameMaster
{
    public const string build_version = "simulation";
    public static Catalog ItemDatabase = new(), MapDatabase = new();
    public static SpeciesCatalog MonsterDatabase = new();
    public static FormCatalog FormDatabase = new();
    public static FormCatalog? _formDatabase = FormDatabase;
}
class Inventory
{
    public Dictionary<ItemData,int> Stock = new();
    public int Reads;
    public bool Fail;
    public int GetAmount(ItemData item)
    {
        Reads++;
        if (Fail) throw new InvalidOperationException();
        return Stock.GetValueOrDefault(item);
    }
}
record Box(object Value)
{
    public Type GetIl2CppType() => Value.GetType();
    public T Unbox<T>() => (T)Value;
}
record EvolutionData(string Key, Box? Value);
class Animon
{
    public string? _formData;
    public FormData? formData;
    private int level;
    public static int LevelReads;
    public int Level { get { LevelReads++; return level; } set => level = value; }
    public List<EvolutionData>? EvolutionDatas = new();
}
class Storage
{
    public List<Animon> Stored = new();
    public int Reads;
    public List<Animon> GetAllAnimon()
    {
        Reads++;
        return Stored;
    }
}
class DaylightController
{
    private static DaylightController? clock;
    public static int Reads;
    public static DaylightController? Instance { get { Reads++; return clock; } set => clock = value; }
    public static bool Morning, Day, Evening, Night;
    public static bool IsMorningTime() => Morning;
    public static bool IsEveningTime() => Evening;
    public static bool IsDayTime(bool encounters) => Day;
    public static bool IsNightTime(bool encounters) => Night;
}
static class Player
{
    public static State PlayerState = new();
    public static List<Animon>? Party;
    public static Inventory? Inventory;
    private static Storage? home;
    public static int StorageReads;
    public static Storage? Anispace { get { StorageReads++; return home; } set => home = value; }
}
class State
{
    public State AniWikiInfo => this;
    public List<AniWikiEntry> Entries = new();
}
record AniWikiEntry(string AnimonFormGUID, bool Seen, bool Caught = false, bool SeenLost = false, bool CaughtLost = false,
             string AnimonGUID = "", int KnowledgeLevel = 0);
enum Weathers { HarshSun, HeavyRain, SandStorm, AshesRain, Snow }
enum EleTypes { NONE, FIRE }
enum EmoTypes { NONE, HORRENS, FUROR }
