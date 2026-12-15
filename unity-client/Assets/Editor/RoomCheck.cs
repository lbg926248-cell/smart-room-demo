using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class RoomCheck {
    public static void Run(){
        EditorSceneManager.OpenScene("Assets/Scenes/LivingRoom.unity");
        Object.FindObjectOfType<RoomClient>().server="http://127.0.0.1:18019";
        SessionState.SetBool("Checking",true);
        EditorApplication.EnterPlaymode();
    }
    [InitializeOnLoadMethod] static void Init(){
        if(SessionState.GetBool("Checking",false))EditorApplication.update+=Check;
    }
    static bool toggled;
    static void Check(){
        if(!EditorApplication.isPlaying)return;
        var room=Object.FindObjectOfType<RoomClient>();
        if(Time.time>18){Debug.LogError("ROOM TIMEOUT");EditorApplication.Exit(1);return;}
        if(!room || !room.Connected || room.Current==null)return;
        if(!toggled){
            Debug.Log("LIVE "+room.server+" "+room.display.text);
            if(room.server!="http://127.0.0.1:18019"){EditorApplication.Exit(2);return;}
            toggled=true;room.Toggle();
        }
        if(room.Current.light_on && room.ceiling.intensity>1 && room.display.text=="23 °C"){
            Debug.Log("ROOM PASS "+room.display.text+" intensity "+room.ceiling.intensity);
            EditorApplication.Exit(0);
        }
    }
}
