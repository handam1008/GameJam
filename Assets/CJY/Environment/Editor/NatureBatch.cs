using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CJY.Nature.Editor
{
    public static class NatureBatch
    {
        // Runs in an isolated project copy; does not focus the user's editor.
        public static void RepairAndCheck()
        {
            try
            {
                NatureSceneBuilder.RepairFromOriginal();
                NatureCapture.After();
            }
            catch(Exception error)
            {
                Debug.LogException(error);
                string[] args=Environment.GetCommandLineArgs();
                int index=Array.IndexOf(args,"-cjyOutput");
                if(index>=0 && index+1<args.Length)
                {
                    Directory.CreateDirectory(args[index+1]);
                    File.WriteAllText(Path.Combine(args[index+1],"batch-failure.txt"),error.ToString());
                }
                EditorApplication.Exit(1);
            }
        }
    }
}
