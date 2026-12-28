(() => {
  const screen=document.getElementById("start-screen"), play=document.getElementById("play"), status=document.getElementById("status"), progress=document.getElementById("progress"), canvas=document.getElementById("canvas"), full=document.getElementById("full"), portrait=document.getElementById("portrait");
  let started=false,loading=false,portraitDismissed=false;
  const coarse=matchMedia("(pointer:coarse)");
  function orientation(){portrait.classList.toggle("shown",!portraitDismissed&&coarse.matches&&innerHeight>innerWidth*1.12);}
  addEventListener("resize",orientation);orientation();
  document.getElementById("portrait-continue").addEventListener("click",()=>{portraitDismissed=true;orientation();});
  full.addEventListener("click",async()=>{
    try{if(document.fullscreenElement)await document.exitFullscreen();else await document.documentElement.requestFullscreen();}catch(e){console.warn("Fullscreen unavailable",e);}
  });
  const missing=Engine.getMissingFeatures({threads:false});
  if(missing.length){status.textContent="Не хватает возможностей браузера: "+missing.join(", ")+". Нужен WebGL 2 и современный браузер с аппаратным ускорением.";status.classList.add("error");play.disabled=true;return;}
  if(typeof DecompressionStream!=="function"){status.textContent="Для загрузки игры обновите браузер до актуальной версии.";status.classList.add("error");play.disabled=true;return;}
  play.addEventListener("click",async()=>{
    if(loading||started)return;
    loading=true;play.disabled=true;play.textContent="Загружаем мир…";progress.hidden=false;
    status.textContent="Загрузка Godot. Не закрывай вкладку.";
    try{
      const engine=new Engine(window.SEAL_GODOT_CONFIG);
      await engine.startGame({canvas,onProgress:(current,total)=>{
        if(total>0&&current>=0){progress.max=total;progress.value=current;status.textContent="Подготовка игрового мира · "+Math.min(100,Math.round(current*100/total))+"%";}
      }});
      started=true;screen.hidden=true;full.hidden=false;canvas.focus();orientation();
    }catch(error){
      status.classList.add("error");status.textContent="Игра не запустилась: "+(error?.message||String(error))+". Обнови браузер или попробуй другой.";
      play.textContent="Перезагрузить страницу";play.disabled=false;play.onclick=()=>location.reload();
    }finally{loading=false;}
  });
})();
