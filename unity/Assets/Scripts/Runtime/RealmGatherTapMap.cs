using UnityEngine;
namespace SealUnity
{
    // One painted snapshot, one activation. Keep Count after invalidation so
    // old visible rows are blocked rather than falling through to other actions.
    public sealed class RealmGatherTapMap<T> where T:class
    {
        readonly T[] items=new T[2];
        readonly string[] ids=new string[2];
        Rect safe;
        public int Count{get;private set;}
        public bool Ready{get;private set;}
        public bool Matches(Rect current)=>safe.Equals(current);
        public T Item(int index)=>Ready&&index>=0&&index<Count?items[index]:null;
        public void Invalidate(){Ready=false;for(int i=0;i<2;i++){items[i]=null;ids[i]=null;}}
        public void Begin(Rect painted){Invalidate();Count=0;safe=painted;}
        public bool Add(T item,string id){
            if(Count>=2||item==null||string.IsNullOrEmpty(id))return false;
            for(int i=0;i<Count;i++)if(ids[i]==id)return false;
            items[Count]=item;ids[Count]=id;Count++;return true;
        }
        public void Finish(){Ready=Count>0;}
        public bool TryTake(int index,Rect current,out T item,out string id)
        {
            item=null;id=null;
            if(!Ready||!Matches(current)||index<0||index>=Count)return false;
            item=items[index];id=ids[index];Invalidate();
            return item!=null&&!string.IsNullOrEmpty(id);
        }
    }
}
