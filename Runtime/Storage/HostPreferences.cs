using UnityEngine;
namespace BicUtil.Storage
{
    public interface IHostPreferences
    {
        bool HasKey(string key);string GetString(string key,string fallback);int GetInt(string key,int fallback);float GetFloat(string key,float fallback);
        void SetString(string key,string value);void SetInt(string key,int value);void SetFloat(string key,float value);void DeleteKey(string key);void DeleteAll();void Save();
    }
    // Opt in only. Native games keep their existing Unity preference store.
    public static class HostPreferences
    {
        public static IHostPreferences Target;
        public static bool HasKey(string key)=>Target?.HasKey(key)??PlayerPrefs.HasKey(key);
        public static string GetString(string key,string fallback="")=>Target==null?PlayerPrefs.GetString(key,fallback):Target.GetString(key,fallback);
        public static int GetInt(string key,int fallback=0)=>Target==null?PlayerPrefs.GetInt(key,fallback):Target.GetInt(key,fallback);
        public static float GetFloat(string key,float fallback=0)=>Target==null?PlayerPrefs.GetFloat(key,fallback):Target.GetFloat(key,fallback);
        public static void SetString(string key,string value){if(Target==null)PlayerPrefs.SetString(key,value);else Target.SetString(key,value);}
        public static void SetInt(string key,int value){if(Target==null)PlayerPrefs.SetInt(key,value);else Target.SetInt(key,value);}
        public static void SetFloat(string key,float value){if(Target==null)PlayerPrefs.SetFloat(key,value);else Target.SetFloat(key,value);}
        public static void DeleteKey(string key){if(Target==null)PlayerPrefs.DeleteKey(key);else Target.DeleteKey(key);}
        public static void DeleteAll(){if(Target==null)PlayerPrefs.DeleteAll();else Target.DeleteAll();}
        public static void Save(){if(Target==null)PlayerPrefs.Save();else Target.Save();}
    }
}
