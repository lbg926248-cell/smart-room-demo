using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;

public static class BuildRoom {
    static Dictionary<string,Material> palette=new Dictionary<string,Material>();
    static Transform group;
    static void Group(string name){group=new GameObject(name).transform;}
    static GameObject Shape(string name,string hex,float x,float y,float z,float w,float h,float d,PrimitiveType type=PrimitiveType.Cube){
        var g=GameObject.CreatePrimitive(type);
        g.name=name;
        g.transform.parent=group;
        g.transform.position=new Vector3(x,y,z);
        g.transform.localScale=new Vector3(w,h,d);
        if(!palette.TryGetValue(hex,out var mat)){
            mat=new Material(Shader.Find("Standard"));
            ColorUtility.TryParseHtmlString("#"+hex,out var color);
            mat.color=color; mat.SetFloat("_Glossiness",.18f);
            var path="Assets/Materials/"+hex+".mat";
            var existing=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(existing)mat=existing; else AssetDatabase.CreateAsset(mat,path);
            palette.Add(hex,mat);
        }
        g.GetComponent<Renderer>().sharedMaterial=mat;
        return g;
    }
    static TextMesh Text(string s,float y,int size) {
        var t=new GameObject("Label").AddComponent<TextMesh>();
        t.transform.parent=group;
        t.transform.position=new Vector3(1.72f,y,3.87f);
        t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.GetComponent<MeshRenderer>().sharedMaterial=t.font.material;
        t.anchor=TextAnchor.MiddleCenter;
        t.fontSize=size; t.characterSize=.047f; t.text=s;
        return t;
    }
    public static void Open(){
        EditorSceneManager.OpenScene("Assets/Scenes/LivingRoom.unity");
        var view=SceneView.lastActiveSceneView;
        if(view){view.pivot=new Vector3(0,1.65f,2); view.rotation=Quaternion.identity; view.size=3.15f; view.orthographic=false;}
        Debug.Log("LIVING ROOM OPEN");
    }
    public static void Create(){
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        const string wood="AB7150", linen="F6E7CE", teal="378479", gold="ED9C40";
        var client=new GameObject("Smart Room").AddComponent<RoomClient>();
        var cam=new GameObject("Main Camera").AddComponent<Camera>();
        cam.tag="MainCamera"; cam.fieldOfView=58;
        cam.transform.position=new Vector3(0,1.65f,-4.3f);
        client.view=cam;
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.56f,.59f,.66f);
        var sun=new GameObject("Daylight").AddComponent<Light>();
        sun.type=LightType.Directional; sun.intensity=.48f;
        sun.transform.rotation=Quaternion.Euler(48,33,0);
        Group("Architecture");
        for(int i=0;i<24;i++)Shape("Oak plank",i%2==0?"C68960":"CA916B",i*.5f-5.75f,-.05f,0,.499f,.1f,12);
        foreach(int side in new[]{-1,1}){
            Shape("Side wall",linen,6*side,2,0,.1f,4,12);
            Shape("Wall","EADDC8",0,2,6*side,12,4,.1f);
        }
        Shape("Ceiling",linen,0,4,0,12,.1f,12);
        for(int i=0;i<19;i++)Shape("Slat",wood,-5.8f+i*.18f,2,5.88f,.12f,4,.12f);
        Group("Art");
        Shape("Frame",wood,-.65f,2.56f,5.86f,2.6f,1.64f,.1f);
        Shape("Paper",linen,-.65f,2.56f,5.79f,2.46f,1.5f,.06f);
        Shape("Sun","ED8042",-.65f,2.56f,5.74f,1,.99f,.04f,PrimitiveType.Sphere);
        Group("Sofa");
        Shape("Base","245A52",0,.32f,4.35f,4.3f,.36f,1.5f);
        foreach(int side in new[]{-1,1}){
            Shape("Seat",teal,.91f*side,.56f,4.22f,1.8f,.22f,1.25f);
            Shape("Back",teal,.91f*side,1,4.95f,1.8f,.98f,.34f);
            Shape("Arm","286A60",2*side,.58f,4.35f,.36f,.89f,1.54f);
            Shape("Cushion",side<0?gold:linen,1.3f*side,1.04f,4.51f,.73f,.72f,.32f).transform.Rotate(10,0,side*12);
        }
        Group("Coffee table");
        Shape("Rug",linen,0,.018f,2.4f,4.9f,.017f,3.2f,PrimitiveType.Cylinder);
        Shape("Top",wood,0,.55f,2.25f,2,.065f,2,PrimitiveType.Cylinder);
        Shape("Pedestal","623D29",0,.26f,2.25f,.86f,.23f,.86f,PrimitiveType.Cylinder);
        Shape("Book",teal,-.3f,.66f,2.22f,.52f,.08f,.34f).transform.Rotate(0,25,0);
        Shape("Cup",linen,.36f,.73f,2.18f,.24f,.11f,.24f,PrimitiveType.Cylinder);
        Group("Planter");
        Shape("Pot","C96543",-3,.4f,4,.86f,.4f,.86f,PrimitiveType.Cylinder);
        for(int i=0;i<12;i++){
            float a=i*2.4f;
            Shape("Leaf",i%2==0?"20604D":"448653",-3+.35f*Mathf.Sin(a),1.36f+.25f*Mathf.Cos(i),4+.35f*Mathf.Cos(a),.35f,1.6f,.38f,PrimitiveType.Sphere).transform.rotation=Quaternion.Euler(28*Mathf.Cos(a),0,-28*Mathf.Sin(a));
        }
        Group("Temperature");
        Shape("Panel","133D39",1.72f,2.2f,4,1.72f,.97f,.16f);
        Text("C L I M A T E",2.47f,26);
        client.display=Text("-- °C",2.12f,90);
        Group("Ceiling lamp");
        Shape("Mount",wood,0,3.88f,1.5f,.75f,.065f,.75f,PrimitiveType.Cylinder);
        Shape("Stem",wood,0,3.66f,1.5f,.12f,.19f,.12f,PrimitiveType.Cylinder);
        client.bulb=Shape("Click to toggle","CEDAE2",0,3.28f,1.5f,.76f,.76f,.76f,PrimitiveType.Sphere).GetComponent<Renderer>();
        var lamp=new GameObject("Warm light").AddComponent<Light>();
        lamp.transform.parent=group;lamp.transform.position=new Vector3(0,2.84f,1.5f);
        lamp.type=LightType.Point;lamp.color=new Color(1,.81f,.53f);lamp.range=10;lamp.intensity=0;
        lamp.shadows=LightShadows.Soft;
        client.ceiling=lamp;
        const string path="Assets/Scenes/LivingRoom.unity";
        if(!EditorSceneManager.SaveScene(scene,path))throw new System.Exception("Save failed");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(path,true)};
        AssetDatabase.SaveAssets();
        Debug.Log("ROOM SAVED");
    }
}




