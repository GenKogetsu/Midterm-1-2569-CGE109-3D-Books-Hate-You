#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;

namespace Kogetsu.Library.Assistant
{
    public static class ScriptGeneratorMenuPackages
    {
        // Unity preserves this GUID when the library is imported or moved with its .meta files.
        private const string ScriptGuid = "c6cb879234f5f89428b60d68ede36e4f";

        private static string FindTemplate(string fileName)
        {
            string scriptPath = AssetDatabase.GUIDToAssetPath(ScriptGuid);
            if (!IsOwnScript(scriptPath))
            {
                // Also support installations whose .meta files have been regenerated.
                scriptPath = null;
                foreach (string guid in AssetDatabase.FindAssets("t:MonoScript"))
                {
                    string candidate = AssetDatabase.GUIDToAssetPath(guid);
                    if (IsOwnScript(candidate))
                    {
                        scriptPath = candidate;
                        break;
                    }
                }
            }

            if (string.IsNullOrEmpty(scriptPath))
                throw new InvalidOperationException("DocAssistant could not locate its ScriptGeneratorMenu script.");

            // Resolve on each use so moving the library never leaves a cached path behind.
            string templatePath = Path.GetDirectoryName(scriptPath).Replace((char)92, (char)47) + "/Templates/" + fileName;
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.TextAsset>(templatePath) == null)
                throw new FileNotFoundException("DocAssistant template is missing. Keep the Templates folder beside ScriptGeneratorMenu.cs.", templatePath);

            return templatePath;
        }

        private static bool IsOwnScript(string path)
        {
            if (string.IsNullOrEmpty(path))
                return false;

            MonoScript script = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
            return script != null && script.GetClass() == typeof(ScriptGeneratorMenuPackages);
        }

        private static string _interfaceTemplatePath => FindTemplate("InterfaceTemplate.txt");
        private static string _enumTemplatePath => FindTemplate("EnumTemplate.txt");
        private static string _structTemplatePath => FindTemplate("StructTemplate.txt");
        private static string _recordStructEventTemplatePath => FindTemplate("RecordStructEventTemplate.txt");

        #region Documentation - Notes
        // --- เมนูในหน้าหลัก (ต่อจาก C# Script) ---
        #endregion
        [MenuItem("Assets/Create/Interface C# Script", false, 81)]
        public static void CreateInterface() => ProjectWindowUtil.CreateScriptAssetFromTemplateFile(_interfaceTemplatePath, "I.cs");

        [MenuItem("Assets/Create/Enum C# Script", false, 82)]
        public static void CreateEnum() => ProjectWindowUtil.CreateScriptAssetFromTemplateFile(_enumTemplatePath, "NewEnum.cs");

        [MenuItem("Assets/Create/Struct C# Script", false, 83)]
        public static void CreateStruct() => ProjectWindowUtil.CreateScriptAssetFromTemplateFile(_structTemplatePath, "NewStruct.cs");

        [MenuItem("Assets/Create/Record Struct Event C# Script", false, 84)]
        public static void CreateRecordStruct() => ProjectWindowUtil.CreateScriptAssetFromTemplateFile(_recordStructEventTemplatePath, "NewRecordStructEvent.cs");

        #region Documentation - Notes
        // --- เมนูในโฟลเดอร์ Scripting (ต่อจาก Script ของ Unity) ---
        #endregion
        [MenuItem("Assets/Create/Scripting/Interface C# Script", false, 81)]
        public static void CreateInterfaceScripting() => ProjectWindowUtil.CreateScriptAssetFromTemplateFile(_interfaceTemplatePath, "I.cs");

        [MenuItem("Assets/Create/Scripting/Enum C# Script", false, 82)]
        public static void CreateEnumScripting() => ProjectWindowUtil.CreateScriptAssetFromTemplateFile(_enumTemplatePath, "NewEnum.cs");

        [MenuItem("Assets/Create/Scripting/Struct C# Script", false, 83)]
        public static void CreateStructScripting() => ProjectWindowUtil.CreateScriptAssetFromTemplateFile(_structTemplatePath, "NewStruct.cs");

        [MenuItem("Assets/Create/Scripting/Record Struct C# Script", false, 84)]
        public static void CreateRecordStructScripting() => ProjectWindowUtil.CreateScriptAssetFromTemplateFile(_recordStructEventTemplatePath, "NewRecordStructEvent.cs");
    }
}
#endif
