using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace SealUnity.Editor
{
    public static class RealmHuntBoardSmoke
    {
        static void Set(object obj,string name,object value)=>obj.GetType().GetProperty(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).SetValue(obj,value);
        static void Check(bool yes,string message){if(!yes)throw new InvalidOperationException("Native hunt board smoke: "+message);}
        public static void Verify()
        {
            foreach(var dims in new[]{new Vector2(640,360),new Vector2(844,390),new Vector2(390,844),new Vector2(320,568),new Vector2(568,320),new Vector2(2048,942)}){
                float scale=DemoHud.LayoutScale(dims.x,dims.y,true);var l=new RealmHuntBoardLayout(dims.x/scale,dims.y/scale,scale);
                foreach(var r in new[]{l.Header,l.Close,l.Art,l.Card,l.Title,l.Status,l.Objective,l.ProgressLabel,l.ProgressTrack,l.RewardXp,l.RewardGold,l.Note,l.Action})Check(l.Screen.Contains(r),"safe-area geometry");
                Check(l.Close.W*scale>=43.99f&&l.Close.H*scale>=43.99f&&l.Action.W*scale>=43.99f&&l.Action.H*scale>=43.99f,"finger target");
                Check(!l.Art.Overlaps(l.Card)&&!l.Close.Overlaps(l.Header)&&!l.Title.Overlaps(l.Status)&&!l.Note.Overlaps(l.Action),"separate cards and actions");
            }
            var illustration=Resources.Load<Texture2D>(DemoProjectBuilder.HuntArtResource);
            Check(illustration&&illustration.width==DemoProjectBuilder.HuntArtWidth&&illustration.height==DemoProjectBuilder.HuntArtHeight,"native original 640×420 insignia imported: "+DemoProjectBuilder.HuntArtDiagnostics());
            var source=AssetDatabase.LoadAssetAtPath<Texture2D>(DemoProjectBuilder.HuntArtPath);
            Check(source&&source.width==illustration.width&&source.height==illustration.height&&AssetDatabase.GetAssetPath(illustration)==DemoProjectBuilder.HuntArtPath,"actual Resources view loads the original imported asset, not a placeholder");
            var importer=AssetImporter.GetAtPath(DemoProjectBuilder.HuntArtPath) as TextureImporter;
            Check(importer!=null&&importer.textureType==TextureImporterType.Default&&importer.textureShape==TextureImporterShape.Texture2D&&importer.npotScale==TextureImporterNPOTScale.None&&!importer.mipmapEnabled,"native UI texture type, unchanged aspect and no mip downscaling");
            var defaults=importer.GetDefaultPlatformTextureSettings();
            Check(defaults.maxTextureSize>=DemoProjectBuilder.HuntArtWidth&&defaults.format==TextureImporterFormat.RGBA32&&defaults.textureCompression==TextureImporterCompression.Uncompressed,"default original art imports uncompressed at full resolution");
            var android=importer.GetPlatformTextureSettings("Android");
            Check(android.overridden&&android.maxTextureSize>=DemoProjectBuilder.HuntArtWidth&&android.format==TextureImporterFormat.RGBA32&&android.textureCompression==TextureImporterCompression.Uncompressed,"Android original art imports uncompressed at full resolution");
            var host=new GameObject("Hunt board smoke host");host.SetActive(false);
            var game=host.AddComponent<DemoBootstrap>();var trade=host.AddComponent<RealmTradeHud>();trade.Game=game;Set(game,"TradeHud",trade);
            var heroObject=new GameObject("Hunt smoke hero");var boardObject=new GameObject("Hunt physical board");
            try{
                var hero=heroObject.AddComponent<FirstPersonHero>();Set(game,"Hero",hero);Set(hero,"Game",game);
                Set(game,"Area",DemoArea.EarthCapital);Set(game,"Economy",new RealmEconomy());
                var board=boardObject.AddComponent<DemoInteractable>();board.action=DemoInteraction.HuntingBoard;
                boardObject.transform.position=hero.AimOrigin+Vector3.forward;
                var p=game.Progress;Check(p.Choose(new RealmCharacter(Kingdom.Earth,RealmClass.Warrior,new[]{10,0,0,0}))&&p.Enlist(Kingdom.Earth),"real hero and oath");
                game.Interact(board);
                Check(trade.HuntBoardOpen&&trade.InputBlocked&&trade.HuntState.Phase==HuntBoardPhase.Available&&!p.HuntActive,"physical interact opens read-only modal");
                Check(!trade.TryHuntAction(HuntBoardAction.Claim),"stale claim rejected");
                Check(trade.TryHuntAction(HuntBoardAction.Accept)&&p.HuntActive&&trade.HuntState.Phase==HuntBoardPhase.Hunting,"explicit accept");
                Check(!trade.TryHuntAction(HuntBoardAction.Accept),"duplicate accept rejected");
                trade.Close();Check(!trade.HuntBoardOpen&&!trade.Open&&trade.InputBlocked,"close and input cooldown");
                Check(!trade.TryHuntAction(HuntBoardAction.Claim),"closed board cannot pay");
                game.Interact(board);Check(trade.HuntBoardOpen&&trade.HuntState.Kills==0,"reopen progress");
                for(int i=1;i<=DemoProgress.HuntGoal;i++){
                    Check(p.RecordHuntKill(),"record gameplay kill");Check(trade.HuntState.Kills==i,"progress from real domain");
                }
                Check(trade.HuntState.Phase==HuntBoardPhase.Ready&&trade.HuntState.Action==HuntBoardAction.Claim,"ready state");
                int gold=p.Gold;var reference=DemoProgress.RestoreState(p.ExportState());reference.Reward(DemoProgress.HuntRewardXp,DemoProgress.HuntRewardGold);
                boardObject.transform.position=hero.AimOrigin+Vector3.forward*10;
                Check(!trade.TryHuntAction(HuntBoardAction.Claim)&&p.Gold==gold,"range rechecked on action");
                boardObject.transform.position=hero.AimOrigin+Vector3.forward;
                Check(trade.TryHuntAction(HuntBoardAction.Claim)&&p.Gold==gold+DemoProgress.HuntRewardGold&&p.Xp==reference.Xp&&p.Level==reference.Level,"actual claim rewards once");
                Check(!trade.TryHuntAction(HuntBoardAction.Claim)&&p.Gold==gold+DemoProgress.HuntRewardGold,"duplicate claim cannot pay");
                Check(trade.HuntState.Phase==HuntBoardPhase.Claimed&&trade.HuntState.Action==HuntBoardAction.None,"claimed button disabled");
                game.Economy.Advance(1440);
                Check(trade.HuntState.Phase==HuntBoardPhase.Available&&trade.HuntState.Kills==0,"new in-game day");
                trade.Close();Set(game,"Area",DemoArea.SkyCapital);game.Interact(board);
                Check(!trade.Open,"non-Earth location cannot open");
            }finally{trade.Close();UnityEngine.Object.DestroyImmediate(boardObject);UnityEngine.Object.DestroyImmediate(heroObject);UnityEngine.Object.DestroyImmediate(host);}
            Debug.Log("Native daily hunt smoke: physical board interaction, read-only opening, safe-area card, explicit accept/claim, real progress/reward, range/realm checks, close and game-day reset.");
        }
    }
}
