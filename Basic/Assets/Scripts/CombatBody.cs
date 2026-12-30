using UnityEngine;
public class CombatBody : MonoBehaviour
{
    SpriteRenderer source,art;
    float left, amount, flash;
    public static CombatBody Bind(SpriteRenderer s){
        if(!s)return null;
        var b=s.gameObject.AddComponent<CombatBody>();
        b.source=s;
        b.art=new GameObject("BodyArt").AddComponent<SpriteRenderer>();
        b.art.transform.SetParent(s.transform,false);
        b.art.sprite=s.sprite;
        b.art.sharedMaterial=s.sharedMaterial;
        b.art.sortingLayerID=s.sortingLayerID;
        b.art.sortingOrder=s.sortingOrder;
        b.art.color=s.color;
        s.enabled=false;
        return b;
    }
    public void Pulse(float scale,bool hit=false){
        amount=scale;left=.21f;
        if(hit)flash=.085f;
    }
    void LateUpdate(){
        if(!source || !art)return;
        float t=1-left/.21f;
        float x=1+amount*Mathf.Cos(t*8)*(1-t)*(1-t);
        art.transform.localScale=new Vector3(x,1/x,1);
        art.color=flash>0 ? Color.white : source.color;
        left=Mathf.Max(0,left-Time.deltaTime);
        flash=Mathf.Max(0,flash-Time.deltaTime);
    }
}
