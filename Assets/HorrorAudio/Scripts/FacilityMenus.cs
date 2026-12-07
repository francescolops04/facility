using UnityEngine;

namespace HorrorAudio
{
    public sealed partial class FacilityGame
    {
        GUIStyle headline, title, body, muted, small, button, primary, centered, toggle;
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
            toggle=new GUIStyle(GUI.skin.toggle){fontSize=19};toggle.normal.textColor=Color.white;toggle.onNormal.textColor=Color.white;
            centered=new GUIStyle(body){alignment=TextAnchor.MiddleCenter};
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
                GUI.color=Accent;GUI.Label(new Rect(x,y,560,28),"IMPIANTO INDUSTRIALE",small);GUI.color=Color.white;
                GUI.Label(new Rect(x-4,y+30,650,90),"FACILITY",headline);
                GUI.Label(new Rect(x,y+128,560,65),"Segui i segnali.\nRipristina l’impianto.",muted);
                if(Button(x,y+223,320,"Gioca",true))OpenPlay();
                if(Button(x,y+285,320,"Impostazioni"))OpenSettings();
                if(Button(x,y+347,320,"Esci"))QuitGame();
                GUI.Label(new Rect(x,h-50,400,24),"FACILITY  /  "+Application.version,small);
                return;
            }
            float left=w/2-300,top=h/2-235;
            Panel(new Rect(left-28,top-26,656,526),new Color(.04f,.065f,.079f,.98f));
            Panel(new Rect(left-28,top-26,4,526),Accent);
            if(Screen==ScreenState.Sharing)
            {
                GUI.Label(new Rect(left,top,600,48),"Prima di giocare",title);
                GUI.Label(new Rect(left,top+70,590,125),"Puoi condividere percorso, direzione della visuale, livelli audio e interazioni della partita per lo studio. L’invio è automatico, senza nome, microfono o video.",body);
                GUI.Label(new Rect(left,top+208,590,55),"La scelta è facoltativa e non cambia il gioco.",muted);
                if(Button(left,top+300,600,"Partecipa e gioca",true))Choose(true);
                if(Button(left,top+362,600,"Gioca senza condividere"))Choose(false);
                if(Button(left,top+424,600,"Indietro"))SetScreen(ScreenState.Menu);
            }
            else if(Screen==ScreenState.Controls)
            {
                GUI.Label(new Rect(left,top,600,48),"Comandi",title);
                string[] keys={"WASD / Frecce","Mouse","E","Spazio / Shift","Esc"};
                string[] actions={"Muoviti","Guarda intorno","Interagisci","Corsa sì/no / corsa tenendo premuto","Pausa e impostazioni"};
                for(int i=0;i<keys.Length;i++)
                {
                    float row=top+75+i*47;
                    GUI.color=Accent;GUI.Label(new Rect(left,row,180,38),keys[i],body);GUI.color=Color.white;
                    GUI.Label(new Rect(left+195,row,405,45),actions[i],body);
                }
                if(Button(left,top+362,600,"Entra nell’impianto",true))DismissControls();
                if(Button(left,top+424,600,"Indietro"))SetScreen(ScreenState.Sharing);
            }
            else if(Screen==ScreenState.Paused)
            {
                GUI.Label(new Rect(left,top,600,48),"In pausa",title);
                GUI.Label(new Rect(left,top+65,600,50),"Prenditi il tempo che serve.",muted);
                if(Button(left,top+170,600,"Riprendi",true))Resume();
                if(Button(left,top+232,600,"Impostazioni"))OpenSettings();
                if(Button(left,top+294,600,"Menu principale"))ReturnToMenu();
                if(Button(left,top+356,600,"Esci dal gioco"))QuitGame();
            }
            else if(Screen==ScreenState.Settings)
            {
                GUI.Label(new Rect(left,top,600,48),"Impostazioni",title);
                GUI.Label(new Rect(left,top+82,600,36),"Sensibilità del mouse",body);
                float sensitivity=GUI.HorizontalSlider(new Rect(left,top+137,600,26),player.sensitivity,.035f,.22f);
                bool bob=GUI.Toggle(new Rect(left,top+203,600,38),player.ViewBob,"  Oscillazione della visuale",toggle);
                bool full=GUI.Toggle(new Rect(left,top+270,600,38),UnityEngine.Screen.fullScreen,"  Schermo intero",toggle);
                if(sensitivity!=player.sensitivity || bob!=player.ViewBob)player.SetPreferences(sensitivity,bob);
                if(full!=UnityEngine.Screen.fullScreen){UnityEngine.Screen.fullScreen=full;PlayerPrefs.SetInt("FacilityFullscreen",full?1:0);}
                if(Button(left,top+424,600,"Indietro",true))CloseSettings();
            }
            else if(Screen==ScreenState.Complete)
            {
                GUI.Label(new Rect(left,top,600,90),"L’impianto è di nuovo attivo",title);
                GUI.Label(new Rect(left,top+115,600,100),"Hai ripristinato tutti e tre i sistemi.\nTempo di gioco: "+elapsed.ToString("F1")+" s",body);
                if(Button(left,top+280,600,"Gioca ancora",true))Restart();
                if(Button(left,top+342,600,"Menu principale"))ReturnToMenu();
                if(Button(left,top+404,600,"Esci dal gioco"))QuitGame();
            }
        }
        void DrawHud(float w,float h)
        {
            Panel(new Rect(22,22,430,117),new Color(.025f,.04f,.045f,.88f));
            GUI.Label(new Rect(40,33,400,36),"RIPRISTINA L’IMPIANTO",new GUIStyle(body){fontStyle=FontStyle.Bold});
            string instruction=Objective();
            GUI.Label(new Rect(40,72,392,58),instruction,muted);
            GUI.Label(new Rect(w/2-12,h/2-18,24,36),"+",centered);
            var aimed=AimedDevice();
            string prompt=null;
            if(AtPumpDoor())prompt=entryGates[1].Ajar?"[ E ]  APRI IL PASSAGGIO":"[ E ]  SOCCHIUDI PER ASCOLTARE";
            else prompt=DevicePrompt(aimed);
            if(prompt!=null)GUI.Label(new Rect(w/2-330,h/2+40,660,48),prompt,centered);
            if (atVentControl && ActivatedCount == 0 && primeTime > 0)
            {
                Panel(new Rect(w/2-110,h/2+88,220,5),new Color(.12f,.18f,.20f));
                Panel(new Rect(w/2-110,h/2+88,220*primeTime/PrimeDuration,5),Accent);
            }
            if((CurrentDevice && !string.IsNullOrEmpty(CurrentDevice.AudioIssue)) || (FacilitySoundscape.Current && !string.IsNullOrEmpty(FacilitySoundscape.Current.Issue)))
                GUI.Label(new Rect(30,160,w-60,60),"Segnale audio non disponibile. Torna al menu e riavvia la partita.",body);
        }
    }
}
