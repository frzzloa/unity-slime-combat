#if UNITY_EDITOR

using UnityEditor;
using UnityEngine;
using NodeCanvas.Framework;

namespace NodeCanvas.Editor
{

    [InitializeOnLoad]
    static class HierarchyIcons
    {
        static HierarchyIcons() {
            EditorApplication.hierarchyWindowItemByEntityIdOnGUI -= ShowIcon;
            EditorApplication.hierarchyWindowItemByEntityIdOnGUI += ShowIcon;
        }

        static void ShowIcon(UnityEngine.EntityId ID, Rect r) {
            if ( !Prefs.showHierarchyIcons ) {
                return;
            }

#if UNITY_6000_3_OR_NEWER
            var go = EditorUtility.EntityIdToObject(ID) as GameObject;
#else
            var go = EditorUtility.InstanceIDToObject(ID) as GameObject;
#endif
            
            if ( go == null ) return;
            var owner = go.GetComponent<GraphOwner>();
            if ( owner == null ) return;
            r.xMin = r.xMax - 16;
            GUI.DrawTexture(r, StyleSheet.canvasIcon);
        }
    }
}

#endif