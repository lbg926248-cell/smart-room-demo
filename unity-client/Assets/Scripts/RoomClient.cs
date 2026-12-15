using UnityEngine;
using System;
using System.IO;
using System.Net.Http;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

public class RoomClient : MonoBehaviour
{
    [Serializable] public class State {
        public string room_id;
        public bool light_on;
        public int brightness, ac_temp;
    }
    public string server = "http://localhost:8000";
    public Light ceiling;
    public Renderer bulb;
    public TextMesh display;
    public Camera view;
    public State Current {get; private set;}
    public bool Connected {get; private set;}
    HttpClient http;
    CancellationTokenSource lifetime;
    Material glass;
    int version;
    bool pending;
    Vector3 press;
    float yaw, pitch, level;
    string message = "Connecting...";

    void Start() {
        Application.runInBackground = true;
        glass = bulb.material;
        glass.EnableKeyword("_EMISSION");
        lifetime = new CancellationTokenSource();
        http = new HttpClient(new HttpClientHandler {UseProxy=false}) {
            Timeout=TimeSpan.FromSeconds(5)
        };
        Listen(lifetime.Token);
    }

    void Apply(string json) {
        Current = JsonUtility.FromJson<State>(json);
        display.text = Current.ac_temp + " °C";
        version++;
    }

    async Task ReadState(CancellationToken token) {
        int before = version;
        using(var response = await http.GetAsync(server+"/api/state",token)) {
            response.EnsureSuccessStatusCode();
            string json = await response.Content.ReadAsStringAsync();
            if (!token.IsCancellationRequested && before==version) Apply(json);
        }
    }

    async void Listen(CancellationToken token) {
        while (!token.IsCancellationRequested) {
            try {
                using(var socket = new ClientWebSocket()) {
                    var uri = new UriBuilder(server) {Scheme=server.StartsWith("https")?"wss":"ws", Path="/ws"};
                    socket.Options.Proxy = null;
                    await socket.ConnectAsync(uri.Uri,token);
                    await ReadState(token);
                    if(token.IsCancellationRequested) return;
                    Connected = true;
                    message = "LIVE";
                    var bytes = new byte[4096];
                    while (!token.IsCancellationRequested) {
                        int count=0;
                        WebSocketReceiveResult part;
                        do {
                            if(count==bytes.Length) throw new IOException("Oversized state");
                            part=await socket.ReceiveAsync(new ArraySegment<byte>(bytes,count,bytes.Length-count),token);
                            if(part.MessageType==WebSocketMessageType.Close) throw new IOException("Disconnected");
                            count+=part.Count;
                        } while(!part.EndOfMessage);
                        if(!token.IsCancellationRequested) Apply(Encoding.UTF8.GetString(bytes,0,count));
                    }
                }
            } catch(Exception e) {
                if(token.IsCancellationRequested) return;
                if(message!="Reconnecting...") Debug.LogWarning(e.Message);
                Connected=false;
                message="Reconnecting...";
                try {await ReadState(token);} catch(Exception) { }
                try {await Task.Delay(2000,token);} catch(OperationCanceledException) {return;}
            }
        }
    }

    public async void Toggle() {
        if(Current==null || pending) return;
        var token=lifetime.Token;
        int before=version;
        pending=true;
        try {
            var json=Current.light_on ? "{\"light_on\":false}" : "{\"light_on\":true}";
            using(var body=new StringContent(json,Encoding.UTF8,"application/json"))
            using(var response=await http.PostAsync(server+"/api/control",body,token)) {
                var result=await response.Content.ReadAsStringAsync();
                if(!response.IsSuccessStatusCode) throw new IOException(result);
                if(!token.IsCancellationRequested && version==before) Apply(result);
            }
        } catch(Exception e) {if(!token.IsCancellationRequested) Debug.LogWarning(e.Message);}
        finally {pending=false;}
    }

    void Update() {
        if(Current!=null) {
            float target=Current.light_on ? Current.brightness/100f : 0;
            level=Mathf.Lerp(level,target,1-Mathf.Exp(-7*Time.deltaTime));
            ceiling.intensity=level*3.8f;
            glass.SetColor("_EmissionColor",new Color(1,.72f,.34f)*(level*2+(Current.light_on ? .12f:0)));
        }
        if(Input.GetMouseButtonDown(0)) press=Input.mousePosition;
        if(Input.GetMouseButton(0)) {
            yaw+=Input.GetAxis("Mouse X")*2;
            pitch=Mathf.Clamp(pitch-Input.GetAxis("Mouse Y")*2,-55,55);
            view.transform.rotation=Quaternion.Euler(pitch,yaw,0);
        }
        view.fieldOfView=Mathf.Clamp(view.fieldOfView-Input.mouseScrollDelta.y*3,40,85);
        if(Input.GetMouseButtonUp(0) && Vector3.Distance(press,Input.mousePosition)<6 &&
           Physics.Raycast(view.ScreenPointToRay(Input.mousePosition),out var hit) &&
           hit.transform==bulb.transform) Toggle();
        if(Input.GetKeyDown(KeyCode.Space)) Toggle();
        if(Input.GetKeyDown(KeyCode.R)) {
            yaw=pitch=0; view.transform.rotation=Quaternion.identity; view.fieldOfView=58;
        }
    }

    void OnGUI() {
        string info=Current==null?"":(Current.light_on?"ON  ":"OFF  ")+Current.brightness+"%    "+Current.ac_temp+" °C";
        GUI.Box(new Rect(16,16,285,28),"HABITAT    /    "+message+"    "+info);
        GUI.Box(new Rect(16,Screen.height-44,355,28),"Drag: look    Scroll: zoom    Space: light    R: reset");
    }

    void OnDestroy() {
        lifetime?.Cancel();
        http?.Dispose();
        lifetime?.Dispose();
        if(glass) Destroy(glass);
    }
}
