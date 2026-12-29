using System;
using System.Collections;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;

namespace SealUnity
{
    // An explicitly separate server wallet. No local inventory or gold ever
    // enters a server mutation. Android connections require HTTPS, no redirects.
    public sealed class RealmMarketClient:MonoBehaviour
    {
        [Serializable] public sealed class Stack {public string item;public int qty,buy_price,sell_price;}
        [Serializable] public sealed class Account {public string id,username;public int gold;public Stack[] stacks;}
        [Serializable] public sealed class Player {public string id,username;}
        [Serializable] public sealed class Listing {public string id,seller,item,kind,house,bidder,status,category;public int qty,price,buyout,high_bid,minimum_bid;public long expires;}
        [Serializable] public sealed class Offer {public string id,sender,target,status;public int offered_gold,requested_gold;public long expires;public Stack[] offered_stacks,requested_stacks;}
        [Serializable] public sealed class Merchant {public string id;public Stack[] stacks,price_table;}
        [Serializable] public sealed class Contract {public string id,requester,requester_name,item,fulfiller,status,title;public int qty,reward;public long created,expires;public bool mine;}
        [Serializable] public sealed class History {public string item,house;public int qty,price,seller_fee,buyer_fee;public long sold_at;}
        [Serializable] public sealed class WorldEvent {public int tick;public string actor,action,detail;}
        [Serializable] sealed class Auth {public string username,password;}
        [Serializable] sealed class AuthResponse {public string account_id,token;public long expires;}
        [Serializable] sealed class ApiError {public string error,message;}
        [Serializable] sealed class ListingResponse {public Listing[] listings;}
        [Serializable] sealed class OfferResponse {public Offer[] offers;}
        [Serializable] sealed class PlayerResponse {public Player[] players;}
        [Serializable] sealed class MerchantResponse {public Merchant[] merchants;}
        [Serializable] sealed class HistoryResponse {public History[] history;}
        [Serializable] public sealed class CatalogItem {public string id,category;}
        [Serializable] sealed class CatalogResponse{public CatalogItem[] items;}
        [Serializable] sealed class WorldResponse {public int tick;public WorldEvent[] events;}
        [Serializable] sealed class ListingCreate {public string request_id,item,kind,house;public int qty,price,duration_hours,buyout;}
        [Serializable] sealed class ContractResponse {public Contract[] contracts;}
        [Serializable] sealed class ContractCreate {public string request_id,item;public int qty,reward,duration_hours;}
        [Serializable] sealed class IdRequest {public string request_id,id;}
        [Serializable] sealed class BidRequest {public string request_id,id;public int amount;}
        [Serializable] sealed class StockRequest {public string request_id,merchant,item;public int qty;}
        public static readonly string[] Houses={"senate_chamber","wind_exchange","pearl_market","crown_foundry"};
        public static readonly string[] HouseNames={"Сенатская торговая палата","Ветряная биржа","Жемчужный торг","Крон-Литейный ряд"};
        public static readonly string[] Merchants={"earth_market","sky_market","water_market","underground_market"};
        public Account Me{get;private set;}
        public Listing[] Listings{get;private set;}=Array.Empty<Listing>();
        public Offer[] Offers{get;private set;}=Array.Empty<Offer>();
        public Contract[] Contracts{get;private set;}=Array.Empty<Contract>();
        public Player[] Players{get;private set;}=Array.Empty<Player>();
        public Merchant[] Markets{get;private set;}=Array.Empty<Merchant>();
        public History[] Prices{get;private set;}=Array.Empty<History>();
        public WorldEvent[] Events{get;private set;}=Array.Empty<WorldEvent>();
        public CatalogItem[] Catalog{get;private set;}=Array.Empty<CatalogItem>();
        public int House{get;private set;}
        public string Status{get;private set;}="Сервер торговли ещё не подключён.";
        string root,token,pendingPath,pendingBody;
        float heartbeat;
        void Update(){if(!Connected){heartbeat=0;return;}heartbeat+=Time.unscaledDeltaTime;if(heartbeat>=60&&!Busy&&!Uncertain){heartbeat=0;StartCoroutine(Heartbeat());}}
        IEnumerator Heartbeat(){Busy=true;yield return Request("world",null,true,(s,_)=>{if(s!=null)Events=Parse<WorldResponse>(s)?.events??Array.Empty<WorldEvent>();});Busy=false;}
        public bool Connected=>!string.IsNullOrEmpty(token);
        public bool Busy{get;private set;}
        public bool Uncertain=>pendingBody!=null;
        static string RequestId()=>Guid.NewGuid().ToString("N");
        public static bool ValidEndpoint(string endpoint,bool editor)
        {
            if(!Uri.TryCreate(endpoint,UriKind.Absolute,out var uri)||!string.IsNullOrEmpty(uri.UserInfo)||!string.IsNullOrEmpty(uri.Query)||!string.IsNullOrEmpty(uri.Fragment))return false;
            return uri.Scheme==Uri.UriSchemeHttps||(editor&&uri.Scheme==Uri.UriSchemeHttp&&uri.IsLoopback);
        }
        static T Parse<T>(string text) where T:class {try{return JsonUtility.FromJson<T>(text);}catch(ArgumentException){return null;}}
        public void Connect(string endpoint,string user,string password,bool register)
        {
            if(Busy||Connected)return;
            if(!ValidEndpoint(endpoint,Application.isEditor)){Status="Нужен адрес HTTPS с действительным сертификатом.";return;}
            if(!Regex.IsMatch(user??"","^[A-Za-z0-9_]{3,24}$")||string.IsNullOrEmpty(password)||password.Length<10||password.Length>128){Status="Логин 3–24 латинских символа; пароль 10–128 символов.";return;}
            root=endpoint.Trim().TrimEnd('/');StartCoroutine(Login(register,JsonUtility.ToJson(new Auth{username=user,password=password})));
        }
        IEnumerator Login(bool register,string body)
        {
            Busy=true;Status="Подключение…";string result=null;
            yield return Request(register?"register":"login",body,false,(value,uncertain)=>result=value);
            if(result!=null){
                var auth=Parse<AuthResponse>(result);
                if(auth==null||string.IsNullOrEmpty(auth.token)){Status="Сервер не вернул сеанс.";Busy=false;yield break;}
                token=auth.token;PlayerPrefs.SetString("realm_market_endpoint",root);Status="Подключено. Данные сервера...";
                yield return RefreshCore();
            }
            Busy=false;
        }
        public void SelectHouse(int house){if(Busy)return;House=Mathf.Clamp(house,0,3);Refresh();}
        public void Refresh(){if(!Busy&&Connected)StartCoroutine(RefreshRoutine());}
        IEnumerator RefreshRoutine(){Busy=true;yield return RefreshCore();Busy=false;}
        IEnumerator RefreshCore()
        {
            yield return Request("me",null,true,(s,_)=>{if(s!=null)Me=Parse<Account>(s);});
            if(!Connected)yield break;
            if(Catalog.Length==0)yield return Request("catalog",null,true,(s,_)=>{if(s!=null)Catalog=Parse<CatalogResponse>(s)?.items??Array.Empty<CatalogItem>();});
            yield return Request("listings?house="+Houses[House],null,true,(s,_)=>{if(s!=null)Listings=Parse<ListingResponse>(s)?.listings??Array.Empty<Listing>();});
            yield return Request("offers",null,true,(s,_)=>{if(s!=null)Offers=Parse<OfferResponse>(s)?.offers??Array.Empty<Offer>();});
            yield return Request("contracts",null,true,(s,_)=>{if(s!=null)Contracts=Parse<ContractResponse>(s)?.contracts??Array.Empty<Contract>();});
            yield return Request("players",null,true,(s,_)=>{if(s!=null)Players=Parse<PlayerResponse>(s)?.players??Array.Empty<Player>();});
            yield return Request("merchants",null,true,(s,_)=>{if(s!=null)Markets=Parse<MerchantResponse>(s)?.merchants??Array.Empty<Merchant>();});
            yield return Request("history?house="+Houses[House],null,true,(s,_)=>{if(s!=null)Prices=Parse<HistoryResponse>(s)?.history??Array.Empty<History>();});
            yield return Request("world",null,true,(s,_)=>{if(s!=null)Events=Parse<WorldResponse>(s)?.events??Array.Empty<WorldEvent>();});
        }
        public void Logout(){if(!Busy&&Connected)StartCoroutine(LogoutRoutine());}
        void ClearSession(){token=null;Me=null;pendingPath=pendingBody=null;Listings=Array.Empty<Listing>();Offers=Array.Empty<Offer>();Contracts=Array.Empty<Contract>();Players=Array.Empty<Player>();Markets=Array.Empty<Merchant>();Prices=Array.Empty<History>();Events=Array.Empty<WorldEvent>();Catalog=Array.Empty<CatalogItem>();}
        IEnumerator LogoutRoutine(){Busy=true;bool revoked=false;yield return Request("logout","{}",true,(s,_)=>revoked=s!=null);ClearSession();Status=revoked?"Сеанс закрыт сервером.":"Выход на телефоне; отзыв серверного токена не подтверждён.";Busy=false;}
        IEnumerator Request(string path,string body,bool auth,Action<string,bool> done)
        {
            if(auth&&!Connected){done(null,false);yield break;}
            using(var req=new UnityWebRequest(root+"/v1/"+path,body==null?"GET":"POST")){
                req.downloadHandler=new DownloadHandlerBuffer();req.timeout=12;req.redirectLimit=0;
                if(body!=null){req.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));req.SetRequestHeader("Content-Type","application/json");}
                if(auth)req.SetRequestHeader("Authorization","Bearer "+token);
                yield return req.SendWebRequest();
                if(req.result!=UnityWebRequest.Result.Success){
                    bool uncertain=auth&&body!=null&&(req.responseCode==0||req.responseCode>=500);
                    if(req.responseCode==401&&auth)ClearSession();
                    string message="Сеть / сервер: "+req.responseCode;
                    try{var error=JsonUtility.FromJson<ApiError>(req.downloadHandler.text);if(error!=null&&!string.IsNullOrEmpty(error.message))message=error.message.Substring(0,Math.Min(180,error.message.Length));}catch(ArgumentException){}
                    Status=uncertain?"Ответ не подтверждён. Повтори тот же запрос; не создавай новый.":message;
                    done(null,uncertain);
                }else{Status="Данные подтверждены сервером.";done(req.downloadHandler.text,false);}
            }
        }
        public void CreateListing(string item,int qty,int price,bool auction,int buyout,int hours)
        {
            Mutate("listings/create",JsonUtility.ToJson(new ListingCreate{request_id=RequestId(),item=item,qty=qty,price=price,kind=auction?"auction":"fixed",house=Houses[House],buyout=auction?buyout:0,duration_hours=hours}));
        }
        public void ListingAction(string id,string action,int bid=0)
        {
            if(action=="bid")Mutate("listings/bid",JsonUtility.ToJson(new BidRequest{request_id=RequestId(),id=id,amount=bid}));
            else if(action=="buy"||action=="cancel")Mutate("listings/"+action,JsonUtility.ToJson(new IdRequest{request_id=RequestId(),id=id}));
        }
        public void StockAction(string merchant,string item,int qty,bool buy)=>Mutate("merchants/"+(buy?"buy":"sell"),JsonUtility.ToJson(new StockRequest{request_id=RequestId(),merchant=merchant,item=item,qty=qty}));
        public void CreateContract(string item,int qty,int reward,int hours)=>Mutate("contracts/create",JsonUtility.ToJson(new ContractCreate{request_id=RequestId(),item=item,qty=qty,reward=reward,duration_hours=hours}));
        public void ContractAction(string id,bool fulfill)=>Mutate("contracts/"+(fulfill?"fulfill":"cancel"),JsonUtility.ToJson(new IdRequest{request_id=RequestId(),id=id}));
        public void OfferAction(string id,bool accept)=>Mutate("offers/"+(accept?"accept":"cancel"),JsonUtility.ToJson(new IdRequest{request_id=RequestId(),id=id}));
        public void CreateOffer(string target,string give,int giveQty,int giveGold,string want,int wantQty,int wantGold)
        {
            // Item/account IDs are server-owned simple identifiers, never arbitrary JSON.
            if(!Regex.IsMatch(target??"","^[a-f0-9]{32}$")||(giveQty>0&&!Regex.IsMatch(give??"","^[a-z0-9_]+$"))||(wantQty>0&&!Regex.IsMatch(want??"","^[a-z0-9_]+$")))return;
            string Asset(string i,int q)=>q>0?"{\""+i+"\":"+q.ToString(CultureInfo.InvariantCulture)+"}":"{}";
            string json="{\"request_id\":\""+RequestId()+"\",\"target\":\""+target+"\",\"offered\":"+Asset(give,giveQty)+",\"requested\":"+Asset(want,wantQty)+",\"offered_gold\":"+giveGold.ToString(CultureInfo.InvariantCulture)+",\"requested_gold\":"+wantGold.ToString(CultureInfo.InvariantCulture)+",\"duration\":3600}";
            Mutate("offers/create",json);
        }
        void Mutate(string path,string body){if(Busy||!Connected||Uncertain)return;pendingPath=path;pendingBody=body;StartCoroutine(MutateRoutine());}
        public void Retry(){if(!Busy&&Connected&&Uncertain)StartCoroutine(MutateRoutine());}
        IEnumerator MutateRoutine()
        {
            Busy=true;bool retry=false;string reply=null;
            yield return Request(pendingPath,pendingBody,true,(s,u)=>{reply=s;retry=u;});
            if(!retry){pendingPath=pendingBody=null;if(reply!=null)yield return RefreshCore();}
            Busy=false;
        }
    }
}
