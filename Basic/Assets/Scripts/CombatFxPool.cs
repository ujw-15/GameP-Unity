using UnityEngine;
using System.Collections.Generic;

// Only cosmetic, non-looping particles. Never suppress a projectile or gameplay event.
public sealed class CombatFxPool : MonoBehaviour
{
    sealed class Slot {
        public GameObject go;
        public ParticleSystem root;
        public Vector3 size;
        public float expiry;
    }
    readonly Dictionary<GameObject,List<Slot>> pools = new Dictionary<GameObject,List<Slot>>();
    readonly List<Slot> live = new List<Slot>(24);
    static CombatFxPool instance;
    Transform staging;
    int frame, extras;
    void Awake(){
        instance=this;
        staging=new GameObject("Inactive FX").transform;
        staging.SetParent(transform,false);
        staging.gameObject.SetActive(false);
    }
    void OnDestroy(){if(instance==this)instance=null;}
    Slot Create(GameObject prefab,List<Slot> group){
        var go=Instantiate(prefab,staging,false);
        go.SetActive(false);
        foreach(var ps in go.GetComponentsInChildren<ParticleSystem>(true)){
            var main=ps.main;
            main.stopAction=ParticleSystemStopAction.None;
            main.maxParticles=Mathf.Min(main.maxParticles,96);
        }
        var s=new Slot{go=go,root=go.GetComponent<ParticleSystem>(),size=go.transform.localScale};
        group.Add(s);
        return s;
    }
    List<Slot> Group(GameObject prefab){
        if(!pools.TryGetValue(prefab,out var list))pools.Add(prefab,list=new List<Slot>());
        return list;
    }
    System.Collections.IEnumerator Start(){
        var gm=GetComponent<RoguelikeGameManager>();
        if(!gm || !gm.player || !gm.enemyPrefab)yield break;
        var e=gm.enemyPrefab.GetComponent<EnemyAI2D>();
        if(!e)yield break;
        foreach(var p in new[]{gm.player.meleeSlashPrefab,gm.player.aoeExplosionPrefab,e.hitEffectPrefab,e.destroyEffectPrefab,gm.player.playerHitPrefab}){
            if(!p)continue;
            var list=Group(p);
            while(list.Count<3){Create(p,list);yield return null;}
        }
    }
    public static void Show(GameObject prefab,Vector3 pos,Quaternion rot,float scale=1,bool extra=false){
        if(!prefab)return;
        if(!instance){
            var obj=Instantiate(prefab,pos,rot);
            obj.transform.localScale*=scale;
            Destroy(obj,2f);return;
        }
        instance.Spawn(prefab,pos,rot,scale,extra);
    }
    void Spawn(GameObject p,Vector3 pos,Quaternion rot,float scale,bool extra){
        if(frame!=Time.frameCount){frame=Time.frameCount; extras=0;}
        if(extra && (live.Count>=14 || extras>=4))return;
        var list=Group(p);
        Slot s=null;
        foreach(var item in list){
            if(!item.go.activeSelf){s=item;continue;}
            if(extra && (item.go.transform.position-pos).sqrMagnitude<.64f && item.expiry-Time.time>1.91f)return;
        }
        if(live.Count>=24 || (s==null && list.Count>=8))return;
        if(extra)extras++;
        if(s==null)s=Create(p,list);
        var tr=s.go.transform;
        tr.SetParent(null,false);
        tr.SetPositionAndRotation(pos,rot);
        tr.localScale=s.size*scale;
        s.go.SetActive(true);
        if(s.root){s.root.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);s.root.Play(true);}
        s.expiry=Time.time+2;
        live.Add(s);
    }
    void LateUpdate(){
        for(int i=live.Count-1;i>=0;i--){
            var s=live[i];
            if(Time.time<s.expiry && s.root && s.root.IsAlive(true))continue;
            if(s.root)s.root.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            s.go.SetActive(false);
            s.go.transform.SetParent(staging,false);
            live.RemoveAt(i);
        }
    }
}
