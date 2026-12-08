using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace HorrorAudio
{
    public sealed partial class FacilityGame
    {
        GUIStyle headline, title, body, muted, small, button, primary, toggle;
        GUIStyle hudObjective, hudHint, hudObjectiveShadow, hudHintShadow;
        string studyOrder = "";
        bool studyUploadAvailable;
        string studyUploadStatus = "Checking online collection…";

        void OpenStudy()
        {
            SetScreen(ScreenState.StudySetup);
            studyUploadAvailable = false;
            studyUploadStatus = "Checking online collection…";
            StartCoroutine(CheckStudyUpload());
        }

        IEnumerator CheckStudyUpload()
        {
            using var request = UnityWebRequest.Get(GameplayRecorder.Endpoint + "?capability=study-v2");
            request.timeout = 5;
            request.redirectLimit = 0;
            yield return request.SendWebRequest();
            studyUploadAvailable = request.result == UnityWebRequest.Result.Success &&
                request.downloadHandler.text == "facility-study-v2";
            studyUploadStatus = studyUploadAvailable ? "Online collection available." :
                "Online collection unavailable. You can save the study locally.";
        }
        Texture2D buttonIdle, buttonHover, buttonAccent;
        static readonly Color Accent=new Color(.46f,.82f,.78f);
        static Texture2D Fill(Color color)
        {
            var texture=new Texture2D(1,1);texture.SetPixel(0,0,color);texture.Apply();return texture;
        }
        void Styles()
        {
            if(title!=null)return;
            headline=new GUIStyle(GUI.skin.label){fontSize=68,fontStyle=FontStyle.Bold};
            title=new GUIStyle(GUI.skin.label){fontSize=30,fontStyle=FontStyle.Bold,wordWrap=true};
            body=new GUIStyle(GUI.skin.label){fontSize=19,wordWrap=true};
            muted=new GUIStyle(body);muted.normal.textColor=new Color(.67f,.75f,.77f);
            small=new GUIStyle(muted){fontSize=13};
            hudObjective=new GUIStyle(GUI.skin.label){fontSize=16,alignment=TextAnchor.MiddleLeft};
            hudObjective.normal.textColor=new Color(.91f,.93f,.93f);
            hudHint=new GUIStyle(hudObjective){fontSize=17,alignment=TextAnchor.MiddleCenter};
            hudHint.normal.textColor=Color.white;
            hudObjectiveShadow=new GUIStyle(hudObjective);
            hudHintShadow=new GUIStyle(hudHint);
            hudObjectiveShadow.normal.textColor=hudHintShadow.normal.textColor=new Color(0,0,0,.88f);
            toggle=new GUIStyle(GUI.skin.toggle){fontSize=19};toggle.normal.textColor=Color.white;toggle.onNormal.textColor=Color.white;
            buttonIdle=Fill(new Color(.12f,.18f,.20f));buttonHover=Fill(new Color(.20f,.31f,.33f));buttonAccent=Fill(Accent);
            button=new GUIStyle(GUI.skin.button){fontSize=20,alignment=TextAnchor.MiddleLeft,padding=new RectOffset(20,20,8,8),border=new RectOffset()};
            button.normal.background=buttonIdle;button.normal.textColor=Color.white;
            button.hover.background=buttonHover;button.hover.textColor=Color.white;
            button.active.background=buttonAccent;button.active.textColor=new Color(.025f,.06f,.07f);
            button.focused.background=buttonHover;button.focused.textColor=Color.white;
            primary=new GUIStyle(button);primary.normal.background=buttonAccent;primary.normal.textColor=new Color(.025f,.06f,.07f);
        }
        void DisposeMenuTextures()
        {
            if(buttonIdle)Destroy(buttonIdle);if(buttonHover)Destroy(buttonHover);if(buttonAccent)Destroy(buttonAccent);
        }
        static void Panel(Rect area,Color color)
        {
            GUI.color=color;GUI.DrawTexture(area,Texture2D.whiteTexture);GUI.color=Color.white;
        }
        bool Button(float x,float y,float width,string label,bool prominent=false) => GUI.Button(new Rect(x,y,width,50),label,prominent?primary:button);
        void OnGUI()
        {
            Styles();
            float scale=Mathf.Max(.1f,Mathf.Min(UnityEngine.Screen.width/1280f,UnityEngine.Screen.height/800f));
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            float w=UnityEngine.Screen.width/scale,h=UnityEngine.Screen.height/scale;
            if(Screen==ScreenState.Playing)
            {
                if(PumpStudy.Active)study?.Draw(w,h,body);else DrawHud(w,h);
                return;
            }
            Panel(new Rect(0,0,w,h),new Color(.014f,.027f,.035f,.88f));
            if(Screen==ScreenState.Menu)
            {
                float x=Mathf.Max(70,w*.11f), y=h/2-215;
                GUI.color=Accent;GUI.Label(new Rect(x,y,560,28),"INDUSTRIAL FACILITY",small);GUI.color=Color.white;
                GUI.Label(new Rect(x-4,y+30,650,90),"FACILITY",headline);
                GUI.Label(new Rect(x,y+128,560,65),"Follow the signals.\nGet the facility back online.",muted);
                if(Button(x,y+223,320,"Play",true))OpenPlay();
                if(Button(x,y+285,320,"Listening study"))OpenStudy();
                if(Button(x,y+347,320,"Settings"))OpenSettings();
                if(Button(x,y+409,320,"Quit"))QuitGame();
                GUI.Label(new Rect(x,h-50,400,24),"FACILITY  /  "+Application.version,small);
                return;
            }
            float left=w/2-300,top=h/2-235;
            Panel(new Rect(left-28,top-26,656,526),new Color(.04f,.065f,.079f,.98f));
            Panel(new Rect(left-28,top-26,4,526),Accent);
            if (Screen == ScreenState.StudySetup)
            {
                GUI.Label(new Rect(left,top,600,48),"Listening study",title);
                GUI.Label(new Rect(left,top+66,600,144),
                    "Wear stereo headphones. Move with WASD, look with the mouse and press E at the panel you choose. Find the sound source in one practice round followed by eight searches. You can stop at any time.",body);
                GUI.Label(new Rect(left,top+181,600,68),
                    "The study saves your movements, choices, and answers. Sharing sends these records without your name, microphone audio, or video.",muted);
                GUI.Label(new Rect(left,top+256,440,40),"Order number from the organiser (1–8)",body);
                studyOrder = GUI.TextField(new Rect(left+452,top+255,75,30),studyOrder,1);
                var enabled = GUI.enabled;
                bool orderValid = int.TryParse(studyOrder,out int order) && order >= 1 && order <= PumpSchedule.OrderCount;
                GUI.enabled = enabled && orderValid && studyUploadAvailable;
                if(Button(left,top+300,600,"Share and start practice",true)) PumpStudy.Begin(this, order-1, true);
                GUI.enabled = enabled && orderValid;
                if(Button(left,top+362,600,"Start practice and save locally")) PumpStudy.Begin(this, order-1, false);
                GUI.enabled = enabled;
                GUI.Label(new Rect(left,top+415,448,65),studyUploadStatus,muted);
                if(Button(left+455,top+424,145,"Back"))SetScreen(ScreenState.Menu);
            }
            else if (Screen == ScreenState.StudyDone)
            {
                GUI.Label(new Rect(left,top,600,48),"Study completed",title);
                GUI.Label(new Rect(left,top+74,600,170),study.CompletionMessage,body);
                GUI.Label(new Rect(left,top+248,600,58),"Session code: "+study.CompletionCode+"\nGive this code to the organiser.",muted);
                if(Button(left,top+424,600,"Main menu",true))ReturnToMenu();
            }
            else if(Screen==ScreenState.Sharing)
            {
                GUI.Label(new Rect(left,top,600,48),"Before you play",title);
                GUI.Label(new Rect(left,top+70,590,125),"You can share your route, where you look, audio levels, and in-game interactions for the study. If you opt in, the game sends this data automatically without your name, microphone recordings, or video.",body);
                GUI.Label(new Rect(left,top+208,590,55),"Sharing is optional and has no effect on gameplay.",muted);
                if(Button(left,top+300,600,"Share and play",true))Choose(true);
                if(Button(left,top+362,600,"Play without sharing"))Choose(false);
                if(Button(left,top+424,600,"Back"))SetScreen(ScreenState.Menu);
            }
            else if(Screen==ScreenState.Controls)
            {
                GUI.Label(new Rect(left,top,600,48),"Controls",title);
                string[] keys={"WASD / Arrow keys","Mouse","E","Space / Shift","Ctrl (hold)","Esc"};
                string[] actions={"Move","Look around","Interact","Toggle run / hold to run",
                    "Crouch to move quietly","Pause and settings"};
                for(int i=0;i<keys.Length;i++)
                {
                    float row=top+66+i*45;
                    GUI.color=Accent;GUI.Label(new Rect(left,row,180,38),keys[i],body);GUI.color=Color.white;
                    GUI.Label(new Rect(left+195,row,405,45),actions[i],body);
                }
                GUI.Label(new Rect(left,top+320,600,36),"Follow the sound. The reticle lights up when you can interact.",muted);
                if(Button(left,top+362,600,"Enter the facility",true))DismissControls();
                if(Button(left,top+424,600,"Back"))SetScreen(ScreenState.Sharing);
            }
            else if(Screen==ScreenState.Paused)
            {
                GUI.Label(new Rect(left,top,600,48),"Paused",title);
                GUI.Label(new Rect(left,top+65,600,50),"Take your time.",muted);
                if(Button(left,top+170,600,"Resume",true))Resume();
                if(Button(left,top+232,600,"Settings"))OpenSettings();
                if(Button(left,top+294,600,"Main menu"))ReturnToMenu();
                if(Button(left,top+356,600,"Quit game"))QuitGame();
            }
            else if(Screen==ScreenState.Settings)
            {
                GUI.Label(new Rect(left,top,600,48),"Settings",title);
                GUI.Label(new Rect(left,top+82,600,36),"Mouse sensitivity",body);
                float sensitivity=GUI.HorizontalSlider(new Rect(left,top+137,600,26),player.sensitivity,.035f,.22f);
                bool bob=GUI.Toggle(new Rect(left,top+203,600,38),player.ViewBob,"  Head bob",toggle);
                bool full=GUI.Toggle(new Rect(left,top+270,600,38),UnityEngine.Screen.fullScreen,"  Fullscreen",toggle);
                if(sensitivity!=player.sensitivity || bob!=player.ViewBob)player.SetPreferences(sensitivity,bob);
                if(full!=UnityEngine.Screen.fullScreen){UnityEngine.Screen.fullScreen=full;PlayerPrefs.SetInt("FacilityFullscreen",full?1:0);}
                if(Button(left,top+424,600,"Back",true))CloseSettings();
            }
            else if (Screen == ScreenState.Failed)
            {
                GUI.Label(new Rect(left,top,600,90),"You lost",title);
                GUI.Label(new Rect(left,top+115,600,112),
                    "The presence followed the sound of your footsteps. After the two heavy knocks, hold Ctrl to crouch and move away from where it heard you.",body);
                if (Button(left,top+280,600,"Retry from the generator",true)) RetryExit();
                if (Button(left,top+342,600,"Main menu")) ReturnToMenu();
            }
            else if(Screen==ScreenState.Complete)
            {
                GUI.Label(new Rect(left,top,600,90),"Facility restored",title);
                GUI.Label(new Rect(left,top+115,600,100),"All three systems are back online.\nTime played: "+elapsed.ToString("F1")+" s",body);
                if(Button(left,top+280,600,"Play again",true))Restart();
                if(Button(left,top+342,600,"Main menu"))ReturnToMenu();
                if(Button(left,top+404,600,"Quit game"))QuitGame();
            }
        }
        void DrawHud(float w,float h)
        {
            string objective = CurrentObjective();
            GUI.Label(new Rect(27,22,510,28),objective,hudObjectiveShadow);
            GUI.Label(new Rect(26,21,510,28),objective,hudObjective);

            if (Blackout && exitPresence && exitPresence.Active)
            {
                bool detected = exitPresence.Investigating;
                var area = new Rect(22, 53, 555, 49);
                Panel(area, detected ? new Color(.32f,.11f,.075f,.89f) : new Color(.025f,.045f,.055f,.87f));
                string guidance = detected ? "It heard you. Hold Ctrl and move away quietly."
                    : "Something is in the loading area. Hold Ctrl to move quietly.";
                GUI.Label(new Rect(area.x+10,area.y,area.width-20,area.height),guidance,hudObjective);
            }

            string hint = InteractionHint();
            float size = hint!=null ? 8f : 4f;
            Panel(new Rect((w-size)*.5f,(h-size)*.5f,size,size),
                hint!=null ? Accent : new Color(.76f,.80f,.80f,.73f));
            if (hint!=null)
            {
                GUI.Label(new Rect(w/2-249,h/2+34,500,29),hint,hudHintShadow);
                GUI.Label(new Rect(w/2-250,h/2+33,500,29),hint,hudHint);
            }
            if (atVentControl && ActivatedCount == 0 && primeTime > 0)
            {
                Panel(new Rect(w/2-110,h/2+66,220,5),new Color(.12f,.18f,.20f));
                Panel(new Rect(w/2-110,h/2+66,220*primeTime/PrimeDuration,5),Accent);
            }
            if ((CurrentDevice && !string.IsNullOrEmpty(CurrentDevice.AudioIssue)) ||
                (FacilitySoundscape.Current && !string.IsNullOrEmpty(FacilitySoundscape.Current.Issue)))
                Panel(new Rect(w/2-3,h/2+14,6,6),new Color(.90f,.27f,.15f));
        }
    }
}
