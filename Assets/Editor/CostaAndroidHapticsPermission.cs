#if UNITY_EDITOR && UNITY_ANDROID
using System.IO;
using System.Xml;
using UnityEditor.Android;

namespace CostaLivre.Editor
{
    // Augments Unity's generated library manifest without replacing its activity,
    // network permissions or other project/SDK metadata.
    internal sealed class CostaAndroidHapticsPermission : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 100;
        public void OnPostGenerateGradleAndroidProject(string path)
        {
            const string android = "http://schemas.android.com/apk/res/android";
            const string permission = "android.permission.VIBRATE";
            string manifest = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            var doc = new XmlDocument { PreserveWhitespace = true };
            doc.Load(manifest);
            var root = doc.DocumentElement;
            foreach (XmlNode child in root.ChildNodes)
                if (child is XmlElement item && item.Name == "uses-permission" &&
                    item.GetAttribute("name", android) == permission)
                    return;
            var use = doc.CreateElement("uses-permission");
            var name = doc.CreateAttribute("android", "name", android);
            name.Value = permission;
            use.Attributes.Append(name);
            if (root["application"] is XmlElement application)
                root.InsertBefore(use, application);
            else
                root.AppendChild(use);
            doc.Save(manifest);
        }
    }
}
#endif
