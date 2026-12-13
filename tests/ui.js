(async()=>{
 const delay=ms=>new Promise(resolve=>setTimeout(resolve,ms));
 const checks=[],errors=[],widths={};
 const check=(k,v)=>{if(!v)errors.push(k);else checks.push(k)};
 const click=sel=>{if(!q(sel))throw Error(sel);q(sel).click()};
 window.addEventListener('error',e=>errors.push(e.message||e.target.src),true);
 window.addEventListener('unhandledrejection',e=>errors.push(String(e.reason)));
 window.displayQA=async name=>{
   go(name==='mini'?'home':name);
   if(name==='tide')click('[data-tide="reset"]');
   if(name==='library')await act('kind','ops');
   q('#notice').hidden=true;
 };
 try{
  check('启动',window.booted);s=api.blank();prefs.tracked=[];book=[];historyLog=[];latest=null;
  go('home');check('空位',document.querySelectorAll('.free').length===8);
  await act('demo','');check('示例',s.lineup.length===8);
  await act('options','');q('#gNames').value='棘刺、蓝毒';await act('addGroup','');await act('addReminder','');
  check('候选组',currentWatch().some(x=>x.name==='棘刺')&&s.upgrades.length===1);
  await act('editShop','');q('#product0').value='棘刺';await act('setShop','');await act('bought','棘刺');
  check('选购',s.owned['棘刺']===1&&!currentWatch().some(x=>x.name==='蓝毒'));
  latest=null;apply({groups:[],upgrades:[],owned:{}});
  await act('unit','0');check('资料',dlg.open&&!!q('.pair'));dlg.close();
  await act('share','');
  for(const fmt of ['sa','hx','json']){
    await act('out',fmt);
    let raw=q('#transfer').value;
    prepareInput(raw);
    check(fmt,previewTeam.lineup.length===8);
    await act('applyTeam','');await act('share','');
  }
  dlg.close();
  go('tide');click('[data-tide="reset"]');click('[data-tide="double"]');click('[data-tide="best"]');
  check('叠层',!!q('.ts-grid')&&!!q('.ts-total')&&q('.ts-grid').children.length===9);
  click('[data-tide="read"]');
  for(const page of Object.keys(tabs)){
    go(page);await delay(300);
    widths[page]=[q('#scroll').clientWidth,q('#scroll').scrollWidth];
    check(page,q('#page').innerText.length>40&&widths[page][1]<=widths[page][0]+2);
  }
  go('library');
  for(const type of Object.keys(types)){
    await act('kind',type);
    check(type,document.querySelectorAll('.dex').length===DB[type].length);
    for(const [i,info] of DB[type].entries()){inspect(type,info);dlg.close()}
  }
  await act('kind','ops');go('home');send('example');
  for(let i=0;i<220&&!latest;i++)await delay(100);
  check('开局识别',latest?.covenants?.length===26);
  if(latest){
    await act('applyRead','merge');
    check('识别写入',s.incomplete.length===10);
  }
  latest=null;send('checkField');
  for(let i=0;i<220&&!latest;i++)await delay(100);
  check('场上重复识别',latest?.units.filter(x=>x.name==='蓝毒').length===2);
  check('地图和商店',latest?.map==='m06'&&latest?.shop.length===5);
  check('资金和回合',latest?.money===6&&latest?.round===7&&latest?.level===3);
  check('升级价格',latest?.upgrade===9);
  if(latest?.notes?.length)errors.push(...latest.notes);
  await act('liveBoard','');check('实况建议与投影',liveView?.units?.length>=5&&!!q('.snapshot'));
  if(latest?.units.length){await act('readUnits','');await act('syncUnits','progress');check('整备与购买',s.owned['罗比菈塔']===1&&s.owned['蓝毒']===2)}
  await act('readCounts','');await act('saveCounts','');check('保存层数',s.layers['坚守']?.permanent===10);
  latest=null;s=api.blank();await act('demo','');apply({round:6,money:12,level:4});go('home');
  await delay(200);
  check('头像',q('.slot .face')?.naturalWidth>0&&q('.marine img')?.naturalWidth>0);
 }catch(e){errors.push(String(e)+' '+e.stack)}
 window.resultQA={ok:!errors.length,checks,errors:errors.slice(0,15),widths};
})();
