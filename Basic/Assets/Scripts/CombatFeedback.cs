using UnityEngine;
using UnityEngine.InputSystem;

public class CombatFeedback : MonoBehaviour
{
    public enum Cue { Swing, Hit, Kill, Hurt, Dash, Magic, Blast, Guard, Slam }
    public static CombatFeedback active;
    [Range(0,1)] public float volume=.45f;
    [Range(0,1)] public float vibration=.55f;
    [Range(0,2)] public float shake=1;
    AudioSource speaker;
    AudioClip[] clips = new AudioClip[9];
    float[] next = new float[9];
    float power, until;
    Gamepad pad;
    void Awake(){
        active=this;
        speaker=gameObject.AddComponent<AudioSource>();
        speaker.playOnAwake=false;
        speaker.spatialBlend=0;
        for(int i=0;i<clips.Length;i++) clips[i]=Build(i);
    }
    static AudioClip Build(int i){
        const int rate=44100;
        float f=new float[]{600,260,170,125,850,540,105,420,78}[i];
        float d=new float[]{.15f,.11f,.24f,.26f,.19f,.23f,.38f,.32f,.32f}[i];
        float noise=new float[]{.95f,.45f,.38f,.29f,.94f,.08f,.55f,.04f,.33f}[i];
        float[] data=new float[(int)(rate*d)];
        var rng=new System.Random(441+i);
        float phase=0,low=0;
        for(int j=0;j<data.Length;j++){
            float t=(float)j/data.Length;
            float hz=f*((i==5||i==7) ? .65f+t : .38f+1.5f*Mathf.Exp(-7*t));
            phase+=2*Mathf.PI*hz/rate;
            low+=Mathf.Clamp(hz/rate*8,.025f,.5f)*((float)rng.NextDouble()*2-1-low);
            float env=i==0||i==4 ? Mathf.Sin(Mathf.PI*t) : Mathf.Min(1,j/48f)*Mathf.Exp(-5*t)*(1-t);
            data[j]=Mathf.Clamp(Mathf.Lerp(Mathf.Sin(phase),low*3,noise),-1,1)*env*.68f;
        }
        var clip=AudioClip.Create(((Cue)i).ToString(),data.Length,1,rate,false);
        clip.SetData(data,0);return clip;
    }
    public static void Play(Cue cue,float strength=0){
        if(!active || !active.isActiveAndEnabled) return;
        active.Emit((int)cue,strength);
    }
    void Emit(int i,float strength){
        float now=Time.unscaledTime;
        if(now>=next[i]){
            next[i]=now+.06f;
            speaker.PlayOneShot(clips[i],volume);
        }
        if(strength<=0)return;
        power=Mathf.Max(power,strength);
        if(vibration<=0 || !Application.isFocused || Gamepad.current==null)return;
        if(pad!=Gamepad.current) StopPad();
        pad=Gamepad.current;
        until=now+.045f+.09f*power;
        pad.SetMotorSpeeds(power*vibration*.7f,power*vibration);
    }
    public Vector3 Offset(){
        power=Mathf.MoveTowards(power,0,Time.unscaledDeltaTime*4.5f);
        return Time.timeScale==0 ? Vector3.zero : new Vector3(Mathf.Sin(Time.unscaledTime*137),Mathf.Cos(Time.unscaledTime*183),0)*(.14f*shake*power);
    }
    void StopPad(){if(pad!=null && pad.added)pad.SetMotorSpeeds(0,0);pad=null;}
    void Update(){if(pad!=null && (Time.unscaledTime>=until || Time.timeScale==0 || vibration==0))StopPad();}
    void OnApplicationFocus(bool focus){if(!focus)StopPad();}
    void OnDisable(){StopPad();power=0;}
    void OnDestroy(){if(active==this)active=null;foreach(var c in clips)if(c)Destroy(c);}
}

