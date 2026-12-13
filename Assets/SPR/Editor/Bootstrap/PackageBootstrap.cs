// Installs the packages the project needs (HDRP, Input System, Visual Studio support) the first time
// the project is opened. Packages are added without a version so Unity picks the one that matches
// the installed editor. This file must not depend on any of those packages.
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace SPR.EditorTools
{
    [InitializeOnLoad]
    static class PackageBootstrap
    {
        static readonly string[] Required =
        {
            "com.unity.render-pipelines.high-definition",
            "com.unity.inputsystem",
            "com.unity.ide.visualstudio",
        };

        const string DoneKey = "SPR.PackageBootstrap.Done";
        static ListRequest _list;
        static AddAndRemoveRequest _add;

        static PackageBootstrap()
        {
            if (SessionState.GetBool(DoneKey, false)) return;
            _list = Client.List(true, false);
            EditorApplication.update += Poll;
        }

        static void Finish()
        {
            SessionState.SetBool(DoneKey, true);
            EditorApplication.update -= Poll;
        }

        static void Poll()
        {
            if (_list != null)
            {
                if (!_list.IsCompleted) return;
                var request = _list;
                _list = null;
                if (request.Status != StatusCode.Success)
                {
                    Debug.LogWarning("[SPR] Could not list packages: " + request.Error?.message);
                    Finish();
                    return;
                }
                var installed = new HashSet<string>(request.Result.Select(p => p.name));
                var missing = Required.Where(r => !installed.Contains(r)).ToArray();
                if (missing.Length == 0)
                {
                    Finish();
                    return;
                }
                Debug.Log("[SPR] Installing required packages: " + string.Join(", ", missing));
                _add = Client.AddAndRemove(missing, null);
                return;
            }

            if (_add != null && _add.IsCompleted)
            {
                if (_add.Status == StatusCode.Success)
                    Debug.Log("[SPR] Packages installed. Next: Window > Rendering > HDRP Wizard > Fix All, then SPR > Create Range Day Scene.");
                else
                    Debug.LogError("[SPR] Package install failed: " + _add.Error?.message);
                _add = null;
                Finish();
            }
        }
    }
}
