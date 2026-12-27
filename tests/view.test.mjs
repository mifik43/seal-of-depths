import test from 'node:test';import assert from 'node:assert/strict';import {castRay,cameraSpace} from '../web/view.mjs';import * as E from '../web/engine.mjs';
test('ray hits nearest solid wall and distance is perspective-correct',()=>{const tiles=[[0,0,0,0,0],[0,1,1,1,0],[0,0,0,0,0]];assert.equal(castRay(tiles,1.5,1.5,1,0).dist,2.5);assert.equal(castRay(tiles,1.5,1.5,-1,0).dist,.5);assert.equal(castRay(tiles,1.5,1.5,0,1).dist,.5);assert.equal(castRay(tiles,1.5,1.5,0,-1).dist,.5);assert.equal(castRay(tiles,1.5,1.5,0,0),null)});
test('all four camera headings project front and right consistently',()=>{for(let i=0;i<4;i++){let h=E.HEADINGS[i],r=E.HEADINGS[(i+1)%4];assert.equal(cameraSpace(4.5,5.5,i,4.5+2*h.dx,5.5+2*h.dy).z,2);assert.equal(cameraSpace(4.5,5.5,i,4.5+r.dx,5.5+r.dy).right,1);assert.equal(cameraSpace(4.5,5.5,i,4.5-h.dx,5.5-h.dy).z,-1)}});
test('raycasts from generated floors never tunnel through walls or leave an invalid distance',()=>{for(let d=1;d<=6;d++){let s=E.createHero({name:'Test',race:'human',classId:'warrior',talent:'fury',seed:42});let f=E.makeFloor(s.seed,d);for(let y=1;y<f.h-1;y++)for(let x=1;x<f.w-1;x++){if(!f.tiles[y][x])continue;for(let h of E.HEADINGS){let ray=castRay(f.tiles,x+.5,y+.5,h.dx,h.dy);assert.ok(ray&&ray.dist>=.5&&!f.tiles[ray.y]?.[ray.x])}}}});

import {dungeonExitPlacement,exitWallHit} from '../web/view.mjs';
test('every dungeon exit is either mounted on a real adjoining wall face or a floor hatch, without moving the saved tile',()=>{
 let hatch=0,wallCount=0;
 for(let seed=1;seed<45;seed++)for(let depth=1;depth<=6;depth++){
  const floor=E.makeFloor(seed,depth),exit=floor.objects.find(o=>o.kind==='exit'),pos=dungeonExitPlacement(floor);
  assert.equal(pos.exit,exit);
  if(!pos.wall){hatch++;assert.ok(E.HEADINGS.every(({dx,dy})=>floor.tiles[exit.y+dy][exit.x+dx]));continue}
  wallCount++;const w=pos.wall;
  assert.equal(floor.tiles[w.y][w.x],0);
  assert.equal(Math.abs(exit.x-w.x)+Math.abs(exit.y-w.y),1);
  const ray=castRay(floor.tiles,exit.x+.5,exit.y+.5,w.dx,w.dy);
  assert.ok(exitWallHit(pos,ray,w.dx,w.dy));
  assert.equal(exitWallHit(pos,ray,-w.dx,-w.dy),false);
 }
 assert.ok(hatch>0&&wallCount>0);
});
