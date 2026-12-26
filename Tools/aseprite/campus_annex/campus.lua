-- Youth Cards | campus architecture, pixel master. Run Aseprite in this directory:
-- aseprite -b --script campus.lua    Native 768 x 512; PNG is exact 2x, 64 PPU.
-- Grid (u,v) = (384+32*worldX,256-32*worldY). Signs are a separate layer. No actor or event baked in.
local W,H=768,512
local I,L,stage,name,src
local fl,min,max,sin,cos,pi=math.floor,math.min,math.max,math.sin,math.cos,math.pi
local function rnd(a,b) return math.random(a,b) end
local function choose(t) return t[rnd(1,#t)] end
local function round(n) return fl(n+0.5) end
local function clamp(n,a,b) return max(a,min(n,b)) end
local function mix(a,b,t)
  return (fl((a>>16)*(1-t)+(b>>16)*t+.5)<<16) | (fl(((a>>8)&255)*(1-t)+((b>>8)&255)*t+.5)<<8) | fl((a&255)*(1-t)+(b&255)*t+.5)
end
local function lighter(c,t) return mix(c,0xffeaba,t) end
local function darker(c,t) return mix(c,0x301e22,t) end
local function begin(n,seed)
  name=n; src=Sprite(W,H,ColorMode.RGB); stage={}; math.randomseed(seed)
end
local function layer(n)
  L=(#stage==0 and src.layers[1] or src:newLayer()); L.name=n; I={}
  stage[#stage+1]={buf=I,layer=L}
end
local function pixel(x,y,c)
  x=round(x); y=round(y)
  if x>=0 and x<W and y>=0 and y<H then I[y*W+x+1]=c end
end
local function rect(x,y,w,h,c)
  x=round(x); y=round(y); local x0=max(0,x); local x1=min(W-1,x+round(w)-1)
  for row=max(0,y),min(H-1,y+round(h)-1) do
    local b=row*W+1; for k=b+x0,b+x1 do I[k]=c end
  end
end
local function line(x,y,u,v,c,size)
  local dx,dy=u-x,v-y; local n=max(1,round(max(math.abs(dx),math.abs(dy))))
  for i=0,n do
    if not size then pixel(x+dx*i/n,y+dy*i/n,c)
    else rect(x+dx*i/n,y+dy*i/n,size,size,c) end
  end
end
local function poly(t,c)
  local lo,hi=H-1,0
  for i=2,#t,2 do lo=min(lo,t[i]); hi=max(hi,t[i]) end
  for y=round(max(lo,0)),round(min(hi,H-1)) do
    local x={};local j=#t-1
    for i=1,#t,2 do
      if (t[i+1]<=y and t[j+1]>y) or (t[j+1]<=y and t[i+1]>y) then
        x[#x+1]=round(t[i]+(t[j]-t[i])*(y-t[i+1])/(t[j+1]-t[i+1]))
      end; j=i
    end
    table.sort(x)
    for k=1,#x,2 do if x[k+1] then rect(x[k],y,x[k+1]-x[k]+1,1,c) end end
  end
end
local function oval(x,y,a,b,c)
  a=round(a); b=max(1,round(b))
  for j=-b,b do local x0=round(math.sqrt(1-(j/b)^2)*a); rect(x-x0,y+j,2*x0+1,1,c) end
end
local function arc(x,y,a,b,c,f,t,stroke)
  f=f or 0; t=t or 2*pi; local n=math.ceil(max(a,b)*(t-f))
  for i=0,n do local r=f+(t-f)*i/n; rect(x+a*cos(r),y+b*sin(r),stroke or 1,stroke or 1,c) end
end
local function frame(x,y,w,h,base,shine,shadow,ink)
  rect(x,y,w,h,ink or 0x392523);rect(x+1,y+1,w-2,h-2,shine or lighter(base,.32));rect(x+2,y+2,w-3,h-3,shadow or darker(base,.38));rect(x+2,y+2,w-4,h-4,base)
end
-- Small non-interactive signs and stair inlays. This layer is deliberately
-- independent of the painted base: no random calls, no extra physics or doors.
local function wayfinding()
  local ink,gold,paper,wood,shade=0x4b3026,0xe0b46e,0xffe9b1,0x754531,0x633724
  local function stamp(x,y,shape,c)
    for j,row in ipairs(shape) do
      for i=1,#row do if row:sub(i,i)=='#' then rect(x+i-1,y+j-1,1,1,c) end end
    end
  end
  -- Exact hand-placed 11-dot glyphs, so the editor does not need a font asset.
  local function plate(x,y,w)
    rect(x+2,y+2,w,17,shade)
    frame(x,y,w,17,wood,gold,0xaa6b3c,ink)
    rect(x+2,y+8,1,1,paper);rect(x+w-3,y+8,1,1,paper)
  end
  local function roomLabel(x,y,fill,a,b)
    -- Same brass rim, fasteners and 11-dot type across all three plaques.
    local w,pad=15,2
    rect(x+1,y+1,w,31,0x976a46)
    rect(x,y,w,31,ink)
    rect(x+1,y+1,w-2,29,fill)
    rect(x+1,y+1,w-2,1,gold)
    rect(x+1,y+29,w-2,1,0xb5773f)
    rect(x+math.floor(w/2),y+2,1,1,paper);rect(x+math.floor(w/2),y+28,1,1,paper)
    stamp(x+pad,y+4,a,0xffefc5)
    stamp(x+pad,y+16,b,0xffefc5)
  end
  local function clubPlate(x,y)
    roomLabel(x,y,0x883a2a,
      {".#......#..","..#.....#..","........#..","####....#..","...#..#####","..#.....#..",".###....#..","#.#.#...#..","..#.....#..","..#.....#..","..#..######"},
      {"###########","#......#..#","#......#..#","#.#######.#","#.....##..#","#....#.#..#","#..##..#..#","#.#....#..#","#.....##..#","#.........#","###########"})
  end
  if name=='SchoolCorridor' then
    layer('07  Brass signs and stair edges')
    -- Thin enamel plates fit in the exposed plaster between timber and furniture.
    -- Both jambs have three exposed pixels before the plaque; clear the 16:9 HUD.
    roomLabel(197,82,0x70412b,
      {"..#..#.#...",".####..#...","..#.#..####","######.#..#","..#...#..#.",".####.##.#.","#..#...#.#.","..##.#..#..","####....#..","..#....#.#.",".##...#...#"},
      {".....#.....","###########","#.........#","..#######..","....#......","...#...#...","..######...",".....#..#..",".#########.",".....#.....","###########"})
    clubPlate(613,82)
    -- East passage to the field; south railing marks the way back to the front gate.
    rect(717,187,4,10,ink);rect(718,188,1,9,gold)
    plate(692,171,46)
    stamp(697,174,{".#...#####.",".#...#...#.","###..#####.",".#..###.###",".#..#.#.#.#",".##.###.###","##.....#...",".#..#######",".#....###..",".#...#.#.#.","##..#..#..#"},paper)
    stamp(710,174,{".#..######.",".#......#..",".#.....#...","###...#....",".#...#.....",".#..#######",".#....#.#.#",".#.#.#..#.#","###.#..#..#","...#..#...#",".....#..##."},paper)
    stamp(724,176,{"....#...",".....#..","......#.","########","......#.",".....#..","....#..."},paper)
    plate(270,409,46)
    stamp(275,412,{"..#....#...","..#.....#..","..#..######","#####......","..#...#..#.",".###.#....#",".##.#.#..#.","#.#....##..","..#....##..","..#...#..#.","..#..#....#"},paper)
    stamp(288,412,{".#..#######","..#.......#","..........#","#.........#","#.........#","#.........#","#.........#","#.........#","#.........#","#.........#","#.......###"},paper)
    stamp(303,413,{"...#...","...#...","...#...","...#...","#..#..#",".#.#.#.","..###..","...#..."},paper)
    -- Collision rails leave x=-1..1 (u=352..415), narrower than the
    -- perspective-painted flight. A dark outer stringer turns into a gold lip.
    for j=0,7 do
      local v=418+j*12
      local inset=math.floor(j*1.1)
      for _,right in ipairs{false,true} do
        local function edge(u,y,w,h,c)
          rect(right and (768-u-w) or u,y,w,h,c)
        end
        edge(337-inset,v,15+inset,12,0x503124)
        edge(337-inset,v,13+inset,6,0x805135)
        edge(337-inset,v+6,13+inset,1,0x946342)
        edge(337-inset,v+7,13+inset,4,0x603b2c)
        edge(348,v,3,12,0x69412d)
        edge(349,v,1,6,0xdaaa66);edge(349,v+7,1,5,0xa46b43)
        if j<2 then
          edge(352,v,7,2,0xf2d08a);edge(352,v+2,7,1,0xc16c40)
        end
      end
    end
  elseif name=='SchoolField' then
    layer('06  Stair trim and pavilion tie')
    -- The paint marks on the two lower risers are repeated at the upper flight.
    for n=0,1 do
      local y=119+8*n
      rect(353-4*n,y,8,2,0xf2d08a);rect(353-4*n,y+2,8,1,0xb45832)
      rect(407+4*n,y,8,2,0xf2d08a);rect(407+4*n,y+2,8,1,0xb45832)
    end
    -- Recessed wooden rails, paired brass end caps, terracotta stripe.
    for _,x in ipairs{347,418} do
      rect(x,92,4,25,0x563826);rect(x+1,94,1,21,0xcc8b4a)
      frame(x-1,90,6,5,0xd3a05c,0xffdf8d,0x875134,0x543428)
      rect(x,98,4,3,0x9f4733); rect(x+1,98,1,3,0xe88252)
    end
    rect(358,45,3,41,0x855535);rect(361,45,2,41,0xbc8851)
    rect(406,45,3,41,0x7b5034);rect(405,45,1,41,0xe6b962)
    rect(363,46,42,2,0x70492d);rect(363,48,42,1,0xa7764a)
  elseif name=='ClubRoom' then
    layer('05  Club plate on east return')
    clubPlate(254,402)
  end
end

local function run()
  wayfinding()
  local bytes,colors={},{}
  local function rgba(c)
    if not c then return '\0\0\0\0' end
    if not colors[c] then colors[c]=string.char(c>>16,(c>>8)&255,c&255,255) end
    return colors[c]
  end
  for _,s in ipairs(stage) do
    local rows={}
    for j=0,H-1 do
      local row={}
      for x=1,W do
        local k=j*W+x; local c=s.buf[k];row[x]=rgba(c)
        if c then bytes[k]=row[x] end
      end; rows[j+1]=table.concat(row)
    end
    local img=Image(W,H,ColorMode.RGB);img.bytes=table.concat(rows)
    local cel=s.layer:cel(1); if cel then cel.image=img else src:newCel(s.layer,1,img,Point(0,0)) end
  end
  local full=Image(2*W,2*H,ColorMode.RGB); local small=Image(W,H,ColorMode.RGB)
  local r1,r2={},{}
  for j=0,H-1 do
    local a,b={},{}
    for i=1,W do local v=bytes[j*W+i] or rgba(nil); a[i]=v;b[i]=v..v end
    r1[j+1]=table.concat(a);local row2=table.concat(b);r2[j+1]=row2..row2
  end
  small.bytes=table.concat(r1); full.bytes=table.concat(r2)
  local path=app.fs.currentPath
  src:saveAs(app.fs.joinPath(path,name..'.aseprite'))
  small:saveAs(app.fs.joinPath(path,name..'-grid.png'))
  full:saveAs(app.fs.joinPath(path,name..'.png'))
  src:close(); stage=nil; I=nil; collectgarbage()
end

-- Sun through a bank of casements: hard-edged warm pools, thin mullion bands.
local function sunlight(x,y,w,h,skew,strength)
  for v=0,h-1 do
    for u=0,w-1 do
      local px=round(x+u+v*skew);local py=round(y+v+u*.20)
      local k=py*W+px+1
      if px>=0 and px<W and py>=0 and py<H and I[k] then
        local a=u%(w/3);local b=v%(h/2)
        local rim=min(u,w-u,v,h-v)
        local f=(a<5 or b<4) and .18 or ((a<7 or b<6) and .63 or 1)
        f=f*max(.2,min(1,rim/5))*(1-.55*fl(5*u/w)/5)
        I[k]=mix(I[k],0xffcf7e,strength*f)
      end
    end
  end
end
local function boards(left,right,top,bottom,h)
  local shades={0x99603a,0x9f673d,0xa16b42,0x95603b,0xa46c43,0x96603b,0x905938,0x9b633b}
  for y=top,bottom,h do
    local x=left-rnd(0,88)
    while x<right do
      local w=rnd(75,145);local c=choose(shades); local hi=lighter(c,.16)
      local x0=max(x,left);local x1=min(right,x+w-1)
      rect(x0,y,x1-x0+1,h,darker(c,.31));rect(x0+1,y+1,x1-x0,h-1,c);rect(x0+2,y+1,x1-x0-2,1,hi)
      for j=1,fl((x1-x0)/7) do
        local u=rnd(x0,x1);local v=y+rnd(2,h-1)
        local gr=choose({darker(c,.11),darker(c,.07),lighter(c,.08),lighter(c,.06)})
        rect(u,v,min(x1-u,rnd(2,17)),1,gr)
      end
      if x1-x0>12 then
        pixel(x1-3,y+3,darker(c,.33)); pixel(x1-3,y+h-2,darker(c,.26))
        if rnd(1,6)==1 then
          local knot=rnd(x0+5,x1-5)
          rect(knot,y+4,5,1,darker(c,.19)); rect(knot-2,y+5,9,1,hi);rect(knot+2,y+5,3,1,darker(c,.16))
        end
      end
      x=x+w
    end
  end
  for y=top,bottom+h do for x=left,right do
    local k=y*W+x+1; local t=min(x-left,right-x,y-top)
    if I[k] then
      local shade=(t<6 and .32 or t<12 and .18 or t<20 and .11 or t<28 and .06 or 0)
      local warm=.085*clamp(fl((240-x*.42-y*.45)/24),0,6)/6
      I[k]=lighter(darker(I[k],shade),warm)
    end
  end end
end
local function wall(x,y,w,h)
  rect(x,y,w,h,0xd4b48e);rect(x,y,w,7,0xbc9774);rect(x,y+7,w,6,0xcba680)
  for i=1,fl(w*h/140) do
    local u,v=rnd(x+1,x+w-5),rnd(y+12,y+h-1)
    local c=choose({0xceb08b,0xddbe9a,0xc7a884});rect(u,v,rnd(1,4),1,c)
    if rnd(1,3)==1 then rect(u+1,v-1,1,1,c) end
  end
  local p=y+h-34;rect(x,p,w,34,0x482c23)
  for u=x,x+w-16,15 do
    local c=choose({0x765037,0x68442f,0x795138,0x735036})
    rect(u+1,p+4,14,27,c);rect(u+1,p+5,1,23,lighter(c,.12))
    for i=1,5 do rect(u+rnd(3,13),p+rnd(5,19),1,rnd(2,10),darker(c,.14)) end
  end
  frame(x,p,w,6,0x875635,0xb58050,0x593a26)
  frame(x,p+27,w,7,0x6b4228,0x99663e,0x46291e)
end

local dark=0x352023
local evergreen={0x243e36,0x365747,0x4f7451,0x71904f,0x95aa59,0xc2c86d}
local forest={0x243e38,0x335448,0x477060,0x648d65,0x85ad6c,0xb5c975}
local gold={0x3f4930,0x596034,0x748546,0x9eaa48,0xc4bd58,0xe3d577}
local function spray(x,y,r,p)
  local j=fl(r*.68)
  oval(x+1,y+2,r+1,j,p[1]);oval(x,y,r,j,p[2])
  for i=1,12 do
    local a=pi*i/6+rnd(-14,14)/100
    local u=x+r*.77*cos(a);local v=y+j*.72*sin(a)
    oval(u+2,v+3,fl(r*.36),fl(r*.26),p[2])
    oval(u,v,fl(r*.35),fl(r*.24),p[clamp(4-round(sin(a)+.66*cos(a)),2,5)])
  end
  for i=1,r*2 do
    local a=rnd(-100,100)*.01;local b=rnd(-90,85)*.01
    if a*a+b*b<=.96 then
      local u=x+r*a; local v=y+j*b; local h=rnd(1,max(2,fl(r*.17)));local c=p[clamp(4-round(b*1.65+a*.55)+rnd(-1,1),2,6)]
      rect(u,v,h+2,h,c);rect(u+2,v-1,h,h,c);pixel(u+h+1,v-2,c)
    end
  end
end
local function tree(x,y,r,p)
  line(x+2,y,x-2,y+r*.91,0x462f28,7);line(x,y+4,x-2,y+r*.8,0x886040,3)
  for i=-1,1,2 do line(x,y+r*.48,x+i*r*.7,y-r*.3,0x573d2f,4) end
  for i=0,8 do local a=i*2*pi/9;spray(x+cos(a)*r*.64,y+sin(a)*r*.47,rnd(fl(.35*r),fl(.55*r)),p) end
  spray(x-.13*r,y-.15*r,fl(.69*r),p)
end
local function pot(x,y,clay,scale)
  local w=scale or 12; local c=clay or 0xa65735
  oval(x+4,y,round(w*1.28),3,0x573424)
  poly({x-w,y-w-1,x+w,y-w-1,x+w-3,y+1,x-w+3,y+1},dark)
  poly({x-w+2,y-w,x+w-2,y-w,x+w-4,y,x-w+4,y},c)
  rect(x-w+5,y-w+2,3,w-4,lighter(c,.42));rect(x+3,y-w+2,3,w-4,darker(c,.35))
  frame(x-w-1,y-w-3,w*2+2,5,c);oval(x,y-w-2,w-1,2,0x553d27)
  for i=1,12 do
    local d=(i%2==0 and -1 or 1);local u=x+d*rnd(1,w);local v=y-w-rnd(6,20)
    line(x,y-w-2,u,v+1,0x445633,2)
    poly({u-d*3,v+7,u-d*3,v+1,u+d*4,v-2,u+d*5,v+2},0x30452c)
    line(u-d*2,v+3,u+d*3,v-1,choose({0x86a144,0xb1bd61,0x648234}),2)
  end
end
local function window(x,y,w,h,n)
  frame(x,y,w,h,0x805432,0xbb8658,0x4d3020)
  frame(x+3,y+3,w-6,h-6,0x543c29,0x473426,0xa66e42)
  rect(x+6,y+6,w-12,h-12,0x93bbbc)
  rect(x+6,y+14,w-12,h-22,0xbfd2be)
  rect(x+6,y+23,w-12,h-29,0xe6deb2)
  for u=x+6,x+w-10,13 do
    local v=y+rnd(22,30)
    rect(u,v,min(rnd(10,15),x+w-u-6),y+h-v-6,0xb4bd83)
    rect(u+3,v+6,6,3,0x9bab69)
  end
  for u=x+12,x+w-15,21 do
    local v=y+rnd(31,41);rect(u-4,v,min(19,x+w-u-2),max(1,y+h-v-6),0x7e9d64);rect(u,v-5,7,6,0x99ae60)
  end
  for u=x+28,x+w-17,54 do
    line(u,y+8,u-19,y+28,0xf6efcc,3); line(u+6,y+8,u-9,y+24,0xeaf0cd)
  end
  for i=1,n-1 do local u=x+round(i*(w-10)/n)+3; frame(u,y+4,5,h-8,0x885536) end
  frame(x+3,y+fl(h*.35),w-6,5,0x925b35)
  frame(x-3,y+h-4,w+6,7,0x945a32,0xe3a869)
end
local function clock(x,y,r)
  oval(x+2,y+2,r+1,r,0x967352);oval(x,y,r,r,dark);oval(x,y,r-2,r-2,0xb87942);oval(x,y,r-3,r-3,0xf7e6bf)
  for i=1,12 do local a=i*pi/6;pixel(x+(r-5)*cos(a),y+(r-5)*sin(a),dark) end
  line(x,y,x-1,y-r+6,dark);line(x,y,x+4,y+2,dark,2);pixel(x,y,0xc55236)
end
local function pennants(x,y,w,n)
  local function y0(i) return y+round(9*sin(pi*i/n)) end
  for i=0,n-1 do
    local a=x+round(w*i/n);local b=x+round(w*(i+1)/n);line(a,y0(i),b,y0(i+1),0x735039)
    local u=fl((a+b)/2);local v=y0(i+.5)+1;local c=({0xb45238,0xe0b65d,0x627b5b,0x688789,0xd79164})[1+(i*2)%5]
    poly({u-6,v,u+6,v,u+1,v+11},darker(c,.27));poly({u-5,v,u+4,v,u+1,v+9},c);rect(u-4,v,8,1,lighter(c,.45))
  end
end
local function door(x,y,oak)
  local t=y-102;local c=oak and 0x83502d or 0x456855
  local darkened=darker(c,.35);local sun=lighter(c,.28)
  rect(x-33,t-4,69,106,0x986e4b);frame(x-34,t-5,68,107,0x65412a,0xb08254)
  frame(x-29,t,58,102,0x3f2720,0x543620)
  frame(x-25,t+3,50,97,c,sun,darkened)
  for j=-22,22,4 do 
    for i=1,2 do rect(x+j,t+rnd(8,76),1,rnd(7,17),darker(c,.19)) end
  end
  frame(x-20,t+9,40,oak and 35 or 41,darkened,dark,0xa17a54)
  rect(x-17,t+12,34,oak and 29 or 35,oak and 0x83a6b8 or 0xeec487)
  rect(x-17,t+12,34,7,oak and 0x627a87 or 0xcc854c)
  line(x+3,t+14,x-14,t+31,0xeee6c8,3);line(x+9,t+15,x-13,t+37,0xd1d8c7)
  if not oak then
    for j=-6,6,12 do rect(x+j,t+11,3,36,0x394e41) end;rect(x-18,t+26,36,3,0x394e41)
  end
  frame(x-19,t+56,38,36,c,darkened,sun)
  rect(x-16,t+59,32,30,darker(c,.09))
  for j=-13,13,9 do rect(x+j,t+60,1,27,darker(c,.21)) end
  frame(x+(oak and -24 or 18),t+47,7,14,0x836550);oval(x+(oak and -21 or 21),t+52,4,4,dark);oval(x+(oak and -21 or 21),t+51,3,3,0xdaaf64);rect(x+(oak and -23 or 19),t+49,3,1,0xffe7b8)
  frame(x-37,y-3,74,6,0x98613b,0xd99d5a)
  rect(x-32,y+3,64,2,0x5e3826)
end
local function notice(x,y,w,h)
  rect(x+2,y+4,w,h,0x895637)
  frame(x,y,w,h,0x98613b,0xe3a055);frame(x+4,y+4,w-8,h-8,0x8a603d,0x5a3b27,0xb68055)
  for i=0,2 do
    local u=x+8+i*fl((w-13)/3);local v=y+rnd(10,15)
    local c=({0xf4d699,0xafc594,0xd88a6e})[i+1]; local ww=fl((w-17)/3)-3
    rect(u+1,v+2,ww,h-22,0x633f29);rect(u,v,ww,h-22,c);rect(u+fl(ww/2),v,2,2,0x763628)
    for j=4,h-26,3 do rect(u+2,v+j,rnd(2,ww-3),1,darker(c,.4)) end
  end
end

local function railing(a,b,y)
  rect(a,y+23,b-a+2,15,0x253f3a);frame(a,y+26,b-a+1,10,0x416458,0x93a56e,0x30473d)
  for x=a+3,b-3,11 do
    rect(x,y+2,4,25,0x263d37);rect(x+1,y+2,2,24,0x709068);rect(x+1,y+5,1,17,0x8a9e71)
  end
  frame(a,y,b-a+1,7,0x865533,0xe3aa60,0x51351f)
  for i=0,4 do
    local x=a+fl(i*(b-a)/4)-3;frame(x,y-1,8,38,0x466350,0x829766);frame(x-2,y-3,12,7,0x9a6838,0xedbd6b)
  end
end
-- Timber side windows, painted along a single wall line. The recessed reveal,
-- transom and sill use the same projected slope. No tied strips on the plaster.
local function sideGlass(x,y,w,h,slope)
  local dark,deep,wood,bright=0x412b22,0x593724,0x8b5833,0xd5a060
  local upper=math.floor(h*.32)
  local split=w>=22 and fl(w/2) or nil
  -- Project the reveal toward the room, including the sill's upper face.
  local lip=slope>0 and -3 or 2
  for j=0,w-1 do
    local u=x+j;local v=y+round(j*slope)
    rect(u+lip,v+2,1,h,0x4a2f24)
    rect(u+lip,v+h-7,1,7,0x794a32)
    rect(u+lip,v+h+2,1,3,0x997151)
  end
  for j=0,w-1 do
    local u=x+j;local v=y+round(j*slope)
    local left,right=j,w-1-j
    -- Keep the jamb vertical and show its shaded inner side.
    local c=(left<1 or right<1) and dark or (left==1 and bright or (right<=2 and deep or wood))
    rect(u,v,1,h,c)
    rect(u,v+h,1,2,0x936d4a)
    rect(u,v,1,3,dark);rect(u,v+3,1,3,0xb0824e)
    if left>=4 and right>=3 then
      rect(u,v+6,1,h-13,0x496069)
      rect(u,v+10,1,h-20,0x8cb4bd)
      rect(u,v+upper+4,1,h-upper-12,0xb3c9bb)
      local near=fl(2*sin(j*.41)+sin(j*.95))
      local far=fl(2*sin(j*.28+1.3)+1.5*sin(j*.64))
      for k=h-27+far,h-9 do
        local hedge=k>=h-18+near
        local leaf=hedge and 0x63815a or 0x92a366
        if (j*13+k*5)%17 <= 2 then leaf=hedge and 0x789252 or 0xa6af74 end
        pixel(u,v+k,leaf)
      end
      -- Soft reflected bands stop cleanly at the muntins.
      local k=slope>0 and j or w-1-j
      if k>5 and k<13 and w>=22 then
        rect(u,v+upper+7+(k-5)*3,1,6,0xd4e0cb)
        rect(u,v+upper+4+(k-5)*3,1,1,0xd4e0cb)
      end
      if w>=26 and k>w-13 and k<w-6 then
        rect(u,v+11+(k-w+13)*2,1,4,0xbcd6cf)
      end
      rect(u,v+upper-1,1,5,deep);rect(u,v+upper,1,1,0xa47342)
      rect(u,v+h-8,1,2,0x684226)
      if split and j>=split-1 and j<=split+1 then
        rect(u,v+5,1,h-11,j==split and 0xab7140 or deep)
      end
    end
    rect(u,v+h-8,1,8,dark);rect(u,v+h-7,1,5,0xb47c43)
  end
  for j=0,w-1 do
    local u=x+j+lip;local v=y+h+round(j*slope)
    rect(u,v-4,1,6,0x543320)
    rect(u,v-4,1,2,0xe5b165)
    rect(u,v-2,1,2,0x965930)
  end
end

local function sky()
  rect(0,0,W,H,0x92b4b4);rect(0,40,W,94,0xb5cbba);rect(0,75,W,52,0xf0d7a5)
  for x=0,W,85 do
    local y=rnd(7,44); local u=x+rnd(0,20)
    for j=1,6 do rect(u+rnd(0,49),y+rnd(-4,4),rnd(16,38),rnd(2,5),0xd9d9bc) end
  end
end
local function parapet(a,b,y)
  rect(a,y,b-a,19,0x372527);frame(a,y,b-a,13,0x684631,0xb08054);rect(a+2,y+4,b-a-4,2,0x8e6243)
end
-- A small brass floor marker and an arrow, hand-lettered at the map's native
-- resolution. The floor beside a flight is its destination, never an E target.
local function storey(x,y,n,arrow)
  local ink,paper=0x402920,0xffedbd
  local w=arrow and 41 or 31
  rect(x+1,y+2,w,21,0x6e452e)
  frame(x,y,w,21,arrow and 0x875232 or 0x714431,0xd7a360,0xad703e,ink)
  local function glyph(u,shape)
    for j,row in ipairs(shape) do for i=1,#row do
      if row:sub(i,i)=='#' then rect(u+(i-1)*2,y+4+(j-1)*2,2,2,paper) end
    end end
  end
  if arrow then
    glyph(x+4,arrow=='up' and {'..#..','.###.','#.#.#','..#..','..#..','..#..','..#..'}
      or {'..#..','..#..','..#..','..#..','#.#.#','.###.','..#..'})
  end
  local u=x+(arrow and 17 or 6)
  glyph(u,n==1 and {'.#..','##..','.#..','.#..','.#..','.#..','###.'}
    or {'.##.','#..#','...#','..#.','.#..','#...','####'})
  glyph(u+10,{'####','#...','#...','###.','#...','#...','#...'})
  rect(x+2,y+2,1,1,paper);rect(x+w-3,y+2,1,1,paper)
end

local function northFlight()
  layer('06  Ground floor · north stair and landing')
  -- Retain the old doors and the courtyard stair; reclaim the middle wall bay.
  wall(227,25,255,131)
  window(236,46,73,63,2)
  frame(234,124,78,32,0x724626,0xb57b45)
  for j=0,2 do
    local a=239+j*23
    frame(a,128,20,24,0x563324,0x472b20,0xb0794b)
    for k=0,3 do
      local h=rnd(11,18)
      rect(a+2+4*k,150-h,3,h,choose({0x9c5143,0x557064,0xd19256,0xdcc495}))
      rect(a+2+4*k,147,3,1,0xf0d595)
    end
  end
  frame(231,120,83,7,0x976038,0xe4b36f);pot(254,120,0xa65432,11)
  -- Recessed opening: the jambs end at the skirting (y=155).
  -- Only one 10 px step sits in front of the wall; no painted floor lane.
  frame(320,29,129,128,0x724525,0xc28a52,0x57341e)
  frame(325,34,119,123,0x4b3125,0x855633)
  rect(329,38,111,118,0xad8961)
  rect(329,38,111,7,0x836041)
  poly({329,38,347,52,347,87,329,155},0x835a3c)
  poly({440,38,421,52,421,87,440,155},0x704730)
  line(329,38,346,52,0xe0b77e)
  line(439,38,421,52,0xb88f62)
  window(349,44,70,36,3)
  frame(343,79,83,7,0x885534,0xd7a163)
  rect(325,155,119,12,0x603a26)
  rect(328,167,116,1,0x845033)
  for i=0,7 do
    local v=86+i*10;local h=39+i*2
    local c=mix(0x8e5935,0xd19653,i/8)
    rect(384-h,v,2*h+1,10,0x4b2d1f)
    rect(384-h+1,v,2*h-1,4,c)
    rect(384-h+2,v,2*h-3,1,lighter(c,.16))
    for j=0,2 do rect(356+rnd(0,52),v+2,rnd(3,8),1,darker(c,.11)) end
    rect(384-h+1,v+4,2*h-1,2,mix(0xbb8543,0xffcd7c,i/8))
    rect(384-h+1,v+7,2*h-1,2,mix(0x643a21,0x93572a,i/8))
  end
  for _,s in ipairs({-1,1}) do
    local a=384+s*39;local b=384+s*54
    for i=0,3 do
      local u=round(a+(b-a)*(i/4));local v=63+i*17
      frame(u-3,v,7,27,0x734526,0xbe8449)
    end
    line(a-4,86,b-4,158,0x422821,8);line(a-3,86,b-3,158,0x855232,6)
    line(a-1,86,b-1,158,0xc4884b,2)
    line(a-4,61,b-4,132,0x43261d,8);line(a-3,61,b-3,132,0x99582b,6)
    line(a-2,62,b-2,133,0xf1bf76,2)
    frame(b-6,134,13,32,0x724326,0xb37e4a)
    frame(b-3,143,7,16,0x885133,0xc38850)
    frame(b-7,129,15,8,0x9c6231,0xf0c07b)
    frame(b-5,126,11,5,0xd3a658,0xffdf91)
  end
  storey(244,29,1)
  storey(439,82,2,'up')
end

-- Upper gallery: the tall bank of windows shows the next school wing above
-- the plane-tree canopy. No painted door suggests an inaccessible room.
local function galleryGlass()
  frame(140,31,488,106,0x754629,0xd99d62)
  frame(144,35,480,98,0x422b23,0x58371e)
  rect(148,39,472,90,0x97c3c9)
  rect(148,57,472,44,0xb4d5ce)
  rect(148,78,472,36,0xe6dbb3)
  for i=0,18 do
    local u=153+rnd(0,386);local v=44+rnd(0,21)
    rect(u,v,23,2,0xe7e4ca);rect(u+6,v-2,9,2,0xe7e4ca)
  end
  for x=148,619 do
    local y=79+round(6*sin(x/43)+5*sin(x/26))
    rect(x,y,1,120-y,0x9cb6a2)
    rect(x,y+11,1,115-y,0x839f88)
  end
  -- A lower tiled roof, with its slender windows and roof ridge in perspective.
  rect(266,88,233,37,0xe1c58d)
  rect(265,90,236,4,0xb88056)
  poly({271,76,493,76,508,90,256,90},0x945440)
  poly({272,77,492,77,503,86,262,86},0xd18c67)
  for x=274,493,9 do line(x,77,x-3,85,0xba6d50);rect(x+1,77,2,6,0xe5a06a) end
  rect(270,75,225,2,0x975d47)
  for x=274,486,18 do
    rect(x,96,12,15,0xf2d9a1);rect(x+1,97,10,14,0x537178)
    rect(x+1,99,10,8,0x81aaad);rect(x+5,97,1,14,0xe8d2a0)
  end
  for x=167,602,18 do spray(x,121+rnd(-8,7),rnd(13,18),evergreen) end
  for _,x in ipairs({176,218,530,589}) do spray(x,99+rnd(-12,5),22,forest) end
  for x=179,591,80 do
    line(x,42,x-24,66,0xe3efdc,3);line(x+8,43,x-14,65,0xd2e5da)
    line(x+36,66,x+16,86,0xd6e7d8)
  end
  for i=1,7 do frame(144+i*60,35,8,99,0x805133,0xd59c5d) end
  frame(143,61,482,6,0x805133,0xd59c5d)
  frame(137,131,494,9,0x945b31,0xeeb477)
end

local function upperCorridor()
  begin('SchoolUpperCorridor',2714)
  layer('01  Tiled eaves above the courtyard')
  sky()
  rect(0,398,768,114,0xaecac0)
  for x=0,767 do
    local y=458+round(9*sin(x/25)+5*sin(x/43))
    rect(x,y,1,512-y,0x799477)
  end
  poly({131,485,271,485,312,512,103,512},0xae5f40)
  poly({129,485,273,485,296,503,112,503},0xc98259)
  for x=136,274,8 do line(x,486,x-9,502,0xd99965,2) end
  rect(128,482,148,4,0x864831)
  for _,x in ipairs({4,109,303,452,584,697,761}) do tree(x,510,rnd(39,59),forest) end
  layer('02  Walnut, gallery border and casement light')
  boards(23,744,144,434,11)
  for _,v in ipairs({183,381}) do
    rect(46,v,677,4,0x794d31);rect(47,v+1,675,1,0xc79357)
  end
  for _,u in ipairs({46,719}) do
    rect(u,183,4,202,0x794d31);rect(u+1,183,1,202,0xc79357)
    for _,v in ipairs({184,383}) do
      poly({u-7,v,u+2,v-8,u+11,v,u+2,v+9},0x70432c)
      poly({u-4,v,u+2,v-6,u+8,v,u+2,v+7},0xd09556)
      poly({u,v,u+2,v-2,u+4,v,u+2,v+3},0x804329)
    end
  end
  sunlight(80,178,130,116,.35,.72)
  sunlight(244,196,129,116,.35,.63)
  sunlight(403,213,129,116,.35,.54)
  sunlight(558,231,112,116,.35,.43)
  layer('03  High windows and southern eaves')
  wall(40,15,689,146)
  frame(29,8,710,18,0x694329,0xb57b45);frame(36,19,696,7,0x824b2a,0xb47a47)
  galleryGlass()
  for _,x in ipairs({42,129,632,717}) do frame(x,23,8,138,0x72482b,0xb27a4d) end
  for _,s in ipairs({false,true}) do
    local function side(x) return s and 767-x or x end
    poly({side(0),0,side(34),9,side(50),24,side(50),160,side(28),434,side(0),434},0x523525)
    poly({side(7),27,side(36),27,side(45),155,side(22),405,side(7),405},0xc5a684)
    line(side(36),151,side(14),413,0x795032,7)
    line(side(42),154,side(18),415,0x563721,3)
    frame(s and 758 or 0,22,10,402,0x6c4127,0xa77242)
  end
  sideGlass(13,111,24,88,-1.72);sideGlass(12,251,14,81,-1.72)
  for _,v in ipairs({66,170,270}) do
    frame(732,v,23,65,0x76512c,0xc18a4b)
    frame(735,v+4,17,56,0xe6ce9b,0xf1dfb1)
    for x=737,748,4 do
      local ink=choose({0x7c9898,0xa6563d,0x728d54})
      rect(x,v+10,2,rnd(16,43),ink)
    end
  end
  layer('04  Student exhibition · paper birds, prints and planters')
  notice(57,58,63,53)
  frame(650,45,58,70,0x75462f,0xd09a58)
  rect(654,49,50,62,0xffdfad)
  rect(658,53,42,46,0x9bc3ba)
  oval(687,64,6,6,0xfbe3a4)
  poly({658,88,668,65,683,88,692,74,699,84,699,99,658,99},0x4f7866)
  poly({658,94,670,82,681,89,695,83,699,90,699,99,658,99},0x88a457)
  rect(667,104,21,1,0xa46943)
  for _,x in ipairs({79,114,208,559,660,695}) do pot(x,160,choose({0xa15835,0xbd713f,0x78523b}),rnd(10,14)) end
  for _,a in ipairs({{201,51,0xf8cf79},{272,74,0xbb6747},{361,51,0xf3dfb0},{480,64,0xdf8862},{548,47,0xf4d482}}) do
    local x,y,c=a[1],a[2],a[3]
    line(x,26,x,y,0x947652)
    poly({x-14,y-4,x-2,y,x+3,y+9,x-9,y+6},darker(c,.34))
    poly({x+1,y+1,x+14,y-7,x+8,y+3,x+3,y+8},c)
    poly({x-11,y-3,x-1,y+1,x+2,y+6},lighter(c,.38))
    line(x+3,y+5,x+8,y-3,0x9b6443,2);rect(x+8,y-3,4,1,0x995533)
  end
  layer('05  Return stair · open centre only')
  rect(326,416,116,96,0x472d20)
  for i=0,7 do
    local y=416+12*i;local w=42+i
    local c=mix(0xc5884a,0x614336,i/8)
    rect(384-w,y,2*w,12,darker(c,.48))
    rect(384-w,y,2*w,7,c)
    rect(384-w,y,2*w,2,lighter(c,.32))
    for _,u in ipairs({352,409}) do rect(u,y,7,2,lighter(c,.48)) end
  end
  for _,s in ipairs({-1,1}) do
    local x=384+s*41
    line(x-5,416,x+s*11-5,511,0x462a20,10)
    line(x-4,416,x+s*11-4,511,0x875333,8)
    line(x-2,416,x+s*11-2,511,0xd5a25f,3)
    frame(x-7,399,15,59,0x4a6350,0x97a76b)
    frame(x-9,395,19,9,0xad7138,0xf5c67a)
  end
  railing(17,335,416); railing(433,751,416)
  for _,x in ipairs({89,264,511,686}) do
    frame(x-26,429,53,18,0xa85d37,0xe19b5c)
    for j=-2,2 do spray(x+j*9,425+rnd(-3,3),10,evergreen) end
    for j=1,11 do
      local u=x+rnd(-20,20);local v=rnd(414,434)
      oval(u,v,2,2,choose({0xfcce80,0xf19568,0xeddd99}));pixel(u,v,0xb4633d)
    end
  end
  layer('06  Floor enamel')
  storey(642,23,2)
  storey(439,390,1,'down')
  run()
end


local function corridor()
  begin('SchoolCorridor',1705)
  layer('01  Courtyard air')
  sky()
  rect(0,110,W,402,0x6c9473)
  for j=0,27 do
    local x=rnd(0,W);local y=rnd(447,521)
    spray(x,y,rnd(22,48),choose({evergreen,forest,gold}))
  end
  tree(731,135,86,forest);tree(7,311,81,evergreen)
  for j=0,10 do spray(730+rnd(0,55),rnd(290,394),rnd(25,35),forest) end
  layer('02  Walnut floor, casement sunshine')
  boards(26,731,147,435,11)
  for i=0,1 do sunlight(67+i*3,181+i*109,130,81,.41,.82) end
  sunlight(314,165,132,104,.46,.39)
  sunlight(475,306,111,76,.39,.24)
  -- Eastern access ramp, unbroken at x=704, y=256.
  boards(712,767,202,298,11)
  for x=690,723 do
    rect(x,205,1,88,({0xa56e45,0x96613b,0xb37a49,0xb67a48})[1+(fl((x-690)/10)%4)])
    for y=206,292,11 do rect(x,y,1,1,0x845233) end
  end
  for x=700,760,11 do rect(x,206,2,87,0x855937);rect(x+2,206,1,87,0xdba362) end
  layer('03  Architecture')
  wall(42,17,684,139)
  frame(32,8,705,19,0x573724,0x926341);frame(35,18,697,6,0x7e4f30)
  for _,x in ipairs({40,218,482,715}) do frame(x,22,9,133,0x654431,0x93613a) end
  -- West and east wall, foreshortened sill and cut-out opening to the field.
  poly({0,0,33,8,49,25,49,155,26,435,0,435},0x3d2a21)
  poly({5,26,36,26,46,148,24,421,5,411},0xb89776)
  line(10,414,35,156,0x815333,9);line(15,415,41,155,0x523525,4)
  frame(0,21,10,401,0x613f27);sideGlass(13,111,25,89,-1.72);sideGlass(12,251,15,81,-1.72)
  poly({726,8,767,28,767,182,728,205,715,157},0x563722)
  poly({731,23,761,38,761,177,733,193,724,153},0xc5a079)
  frame(719,20,9,136,0x72442e);line(719,154,731,206,0x654025,6)
  frame(727,191,41,14,0x6d4730,0xbe8550);frame(719,182,11,27,0x78512f)
  frame(717,293,51,10,0x604128,0xd29b60);frame(717,283,10,31,0x6c4829)
  poly({719,305,767,317,767,438,723,438},0x543421)
  poly({727,312,759,319,759,425,729,425},0xbc926d)
  frame(718,302,10,130,0x71452d)
  layer('04  Class, studio, and bulletin')
  door(160,160,true);door(576,160,false)
  window(248,44,207,68,5)
  clock(515,73,15)
  notice(632,62,75,49)
  frame(56,59,55,53,0x4e6650);frame(59,62,49,47,0x3d5e4d)
  for j=0,2 do
    local u=64+14*j;rect(u,71,10,16,choose({0xeee0b6,0xf4c17f,0xc6d597}))
    rect(u+3,70,4,2,0xd98a51);rect(u+1,77,7,1,0x958268);rect(u+1,81,4,1,0x958268)
  end
  rect(66,94,25,2,0xabc29c);rect(67,98,31,1,0xabc29c)
  pennants(512,31,148,9)
  -- Transom: distinct small colored ceramic tiles rather than baked labels.
  frame(144,33,32,14,0x4f674e,0xdca867)
  for i=0,1 do
    poly({149+11*i,36,156+11*i,36+2*(1-i),156+11*i,44,149+11*i,42},0xfbe5ae)
  end
  for i=0,5 do
    local a=i*pi/3;oval(576+4*cos(a),41+4*sin(a),3,3,0xeab86a)
  end;oval(576,41,3,3,0xb75738)
  -- Built-in narrow pigeonholes and planters (outside walkable area).
  frame(269,126,168,31,0x784626,0xce8650)
  for i=0,6 do
    local u=274+i*23;frame(u,131,19,21,0x593521,0x422c23,0xa67245)
    if i%3~=2 then
      for j=0,rnd(1,3) do local h=rnd(6,15);rect(u+2+4*j,150-h,3,h,choose({0x9c5143,0x596556,0xd19256,0xdcc495}));rect(u+2+4*j,146,3,1,0xf0d595) end
    end
  end
  frame(266,121,174,7,0x965e36,0xe3ae69)
  pot(283,121,0x9c6941,10);pot(411,121,0x9d4e33,10);pot(680,155,0xa66943,13)
  pot(87,155,0xa75335,13);pot(513,155,0x796043,10)
  for _,x in ipairs({160,576}) do
    local c=x==160 and 0x9b6b3e or 0x5b714d
    frame(x-31,165,63,13,c,lighter(c,.25),darker(c,.25),0x69452b)
    rect(x-25,169,51,1,lighter(c,.32));rect(x-25,173,51,1,lighter(c,.32))
  end
  layer('05  Open south stair and rail')
  rect(325,419,119,93,0x452e26)
  for j=0,7 do
    local t=j/8;local w=52+fl(j*1.1); local y=418+j*12
    local step=mix(0xbe8650,0x614335,t)
    rect(384-w,y,2*w,7,step);rect(384-w,y,2*w,2,lighter(step,.28));rect(384-w,y+7,2*w,5,darker(step,.46))
    rect(384-w+6,y+2,5,4,darker(step,.19));rect(384+w-13,y+2,5,4,darker(step,.19))
  end
  for _,d in ipairs({-1,1}) do
    line(384+d*52,418,384+d*69,511,0x352924,6)
    line(384+d*54,418,384+d*70,511,0x875535,4)
    line(384+d*53,418,384+d*70,511,0xe1a96a)
  end
  railing(18,328,420);railing(440,753,420)
  for _,x in ipairs({23,328,440,750}) do frame(x-7,410,14,49,0x416050,0x9c9c61);frame(x-9,406,18,9,0x925835,0xe9b06a) end
  for _,x in ipairs({55,122,665,705}) do
    frame(x-22,435,45,16,0xa35733,0xd98e4e)
    for k=-2,2 do spray(x+k*8,431+rnd(-4,3),8,evergreen) end
    for i=1,8 do local u=x+rnd(-17,17);local v=rnd(422,435); rect(u,v,4,3,choose({0xfcce80,0xf19568,0xeddd99}));pixel(u+1,v+1,0xc76942) end
  end
  for _,x in ipairs({2,165,276,499,635,764}) do tree(x,521,rnd(34,60),forest) end
  northFlight()
  run()
end

-- Track: distance from one horizontal segment. The five rails share the same
-- centres. No squashing the ends, no straight vertical segment between arcs.
local function runningSurface()
  local a,b,cy=202,565,296
  local function capsule(r,c)
    for j=-r,r do
      local t=round(math.sqrt(r*r-j*j))
      rect(a-t,cy+j,b-a+1+2*t,1,c)
    end
  end
  -- Paved perimeter, stone kerb, rubber binder, four 11px lanes.
  rect(0,129,W,335,0x849951)
  for x=0,767,42 do rect(x,131,21,332,0x899e56) end
  for j=1,1620 do
    local u,v=rnd(0,767),rnd(133,457)
    rect(u,v,rnd(1,4),1,choose({0x798d49,0x748b4c,0x9fa952,0x92a556}))
  end
  rect(0,128,768,13,0x8c7552)
  for x=-2,767,32 do
    rect(x,128,31,11,0xb89e6f);rect(x+1,129,29,1,0xd7b67f)
  end
  rect(0,140,768,1,0x625b3c)
  capsule(154,0x687346);capsule(152,0xcbb785);capsule(150,0xaa946e)
  capsule(147,0x754533);capsule(145,0x8f503b)
  local rails={0xb3664d,0xb96d50,0xb46549,0xac6048}
  for j=0,3 do
    local r=144-11*j
    capsule(r,j==0 and 0xf2d59f or 0xe4af80)
    capsule(r-2,rails[j+1])
    -- A faint granular surface; lane lines remain completely unbroken.
    for i=1,1100 do
      local u,v=rnd(59,708),rnd(153,439)
      local d=(u-clamp(u,a,b))^2+(v-cy)^2
      if d<(r-3)^2 and d>(r-11)^2 then
        pixel(u,v,choose({0xbd7353,0xa95d45,0xba6a4a}))
      end
    end
  end
  capsule(100,0xf7d9a1);capsule(98,0x76543e);capsule(97,0x6c864d);capsule(94,0x84964f)
  -- Only the finish and relay marks, not a ladder of lines over the running lanes.
  for i=0,3 do
    local v=154+11*i
    rect(279-8*i,v,2,9,0xf1d198)
    rect(488+8*i,584-v,2,9,0xf1d198)
    rect(493,v+3,6,2,0xecd094);rect(268,588-v,6,2,0xecd094)
  end
  local nums={{'.#.','##.','.#.','.#.','###'},{'###','..#','###','#..','###'},
    {'###','..#','###','..#','###'},{'#.#','#.#','###','..#','..#'}}
  for _,side in ipairs{-1,1} do
    local x=side==-1 and 537 or 229
    rect(x,side==-1 and 152 or 396,2,45,0xffdea9)
    for j=1,4 do
      local y=296+side*(95+11*j)
      for r,row in ipairs(nums[j]) do
        for k=1,3 do if row:sub(k,k)=='#' then pixel(x-9+k,y+r-3,0xffe4af) end end
      end
    end
  end
  -- Matte, striped infield. The baskets and their posts are wholly inside lane 1.
  for u=145,617,28 do
    local t=math.min(88,fl(math.sqrt(93^2-(u-clamp(u,a,b))^2)))
    rect(u,cy-t,min(14,619-u),2*t+1,0x7a924f)
  end
  local white,ink,paint=0xf5dfaf,0xe4d5a6,0x47776b
  rect(171,205,426,183,0x4c6142);rect(172,206,424,181,0x496e5c)
  rect(173,207,422,179,0x658971)
  for u=174,588,36 do rect(u,208,min(18,594-u),177,0x618670) end
  for i=1,355 do rect(rnd(175,580),rnd(209,383),rnd(2,9),1,choose({0x6d9074,0x618569,0x628973})) end
  rect(178,212,412,2,white);rect(178,379,412,2,white)
  oval(384,296,32,28,paint);arc(383,295,32,28,white,0,2*pi,2)
  rect(383,213,2,167,ink);oval(384,296,6,5,0x5b846d);arc(384,296,6,5,white)
  for _,d in ipairs({-1,1}) do
    local x=d<0 and 178 or 588
    local q=x-82*d
    rect(min(x,q),266,84,61,paint)
    rect(x,213,2,167,white);rect(min(x,q),265,84,2,white);rect(min(x,q),326,84,2,white)
    rect(q,266,2,61,white)
    local st=d==1 and .5*pi or -pi*.5
    arc(q,295,28,26,ink,st,st+pi,2)
    for j=0,8 do arc(q,295,28,26,ink,st+pi+j*.349,st+pi+j*.349+.17,2) end
    arc(x-18*d,295,108,72,white,st,st+pi,2)
    rect(min(x-18*d,x),223,20,2,white);rect(min(x-18*d,x),367,20,2,white)
    arc(x-9*d,295,21,15,ink,st,st+pi,2)
    for j=0,3 do rect(x-d*(15+j*16),261,2,4,ink);rect(x-d*(15+j*16),328,2,4,ink) end
    -- Paired painted shoe-depth marks at each free-throw line.
    for _,dv in ipairs{-9,9} do rect(q-10*d,295+dv,4,2,0xeec87f) end
  end
end
local function bleacher(x,y,w)
  rect(x+3,y+50,w+12,8,0x735b3b)
  for j=0,3 do
    local u=x-j*3; local v=y+13*j;local span=w+6*j
    rect(u,v,span,14,0x524337);rect(u+1,v+2,span-2,11,0x8f8268)
    for k=6,span-10,35 do rect(u+k,v+6,1,7,0x716854) end
    rect(u,v,span,7,0xbaa678);rect(u+1,v+5,span-2,2,0xe6c887)
    local c=j%2==0 and 0x52766b or 0x48685e
    for a=2,span-14,16 do
      frame(u+a,v-2,15,8,c,0x87a17a,0x394c40,0x4c4b37)
      rect(u+a+3,v-2,10,1,0xa8b17a)
    end
  end
  for _,u in ipairs({x+2,x+w-3}) do 
    line(u,y-15,u,y+9,0x475348,3);line(u+1,y-15,u+1,y+9,0xb8b790)
    local d=(u<x+w/2 and -1 or 1)
    line(u+12*d,y+31,u+12*d,y+51,0x475348,3);line(u+12*d+1,y+31,u+12*d+1,y+51,0xe3d9ae)
    line(u,y-15,u+12*d,y+31,0x394c43,3);line(u,y-16,u+12*d,y+30,0xefddb0)
  end
end
local function basket(x,y,d)
  -- Base outside the run lane. Upright and rim project inward over the sideline.
  frame(x-12,y-10,25,13,0x426358,0x8caa88)
  frame(x-6,y-85,13,81,0x416659,0x90a97e)
  line(x,y-36,x+41*d,y-71,0x2c4d43,5);line(x,y-36,x+41*d,y-71,0x7b9b74,2)
  rect(min(x,x+42*d),y-77,47,7,0x324b40);rect(min(x,x+42*d),y-77,47,2,0x8f9c71)
  local a=x+43*d;local v=y-73
  local function board(r,h,c,offset)
    local z=a+(offset or 0)*d
    poly({z-d*r,v-h-r*.59,z+d*r,v-h+r*.59,z+d*r,v+h+r*.59,z-d*r,v+h-r*.59},c)
  end
  board(13,22,0x253f38);board(12,20,0x50816f);board(10,18,0xefdeb0)
  board(6,10,0xbf6644);board(5,8,0xd9d5aa)
  local u=a+9*d
  for j=-6,6,3 do line(u+j,v+7,u+j*.66,v+19,0xefe1c2) end
  arc(u,v+14,5,2,0xe8d3a1);arc(u,v+18,4,2,0xf2dca8)
  arc(u,v+8,8,3,0x7f3b29,0,2*pi,2);arc(u,v+7,8,3,0xe86b3e,0,2*pi,2)
end

-- The equipment window, the basketball in the window and the held ball use one
-- hand-authored pixel pattern. No text font, procedural icon or substitute emoji.
local function fieldBall(x,y)
  local rows={
    '.....#####.....','...##cbcba##...','..#abccbcccb#..','.#abaccbccccb#.',
    '.#abcccbccccb#.','#cbbcccbccccbb#','#bccbbbbbbbbcd#','#cbbcccbccccbd#',
    '#ccbcccbcccdbd#','#cccbccbcccbed#','.#dccbcbddbee#.','.#eddcbbdbeee#.',
    '..#edddbbeee#..','...##debee##...','.....#####.....'}
  local pal={['#']=0x412724,a=0xffcf81,b=0x6c3427,c=0xe98647,d=0xc25b37,e=0x993e2c}
  for v,row in ipairs(rows) do
    for u=1,#row do local c=pal[row:sub(u,u)];if c then pixel(x+u-1,y+v-1,c) end end
  end
end

local function storageRoom()
  -- Tiled awning and the same wall, brass, mullions and threshold as the gallery.
  poly({521,115,702,115,733,138,555,138},0x816546)
  rect(524,29,180,100,0x4a3026);wall(526,34,175,93)
  rect(528,42,168,10,0x9b7051);rect(528,52,168,3,0xba8c64)
  for _,u in ipairs{523,694} do
    frame(u,38,9,89,0x815031,0xc88d4e,0x56362a)
    frame(u-2,112,13,16,0x80624a,0xe0b779)
  end
  -- A shaded, open double door; stacked mats and striped poles are visible inside.
  frame(557,50,61,78,0x713d2b,0xd29a5b,0x4d2e27)
  frame(561,53,53,74,0x372b2a,0x593f30,0x54362b)
  for _,u in ipairs{568,572,576,580} do
    line(u,113,u-3,65,0xa37749,2);line(u,113,u-3,65,0xe3c78c)
    rect(u-3,69,2,7,0xb64e34);rect(u-2,81,2,7,0xaa4933)
  end
  for i=0,3 do
    local v=85+8*i
    frame(587,v,23,9,i%2==0 and 0x657c78 or 0x946451,0xada076,0x4a483e)
    rect(592,v+1,2,6,0x614936);rect(605,v+2,3,1,0xd09f66)
  end
  rect(563,115,49,9,0x695041);rect(565,116,45,2,0x91735a)
  poly({559,123,615,123,621,130,551,130},0xdfbd87);rect(550,130,73,3,0x7c5237)
  rect(557,128,60,2,0xffdf9d);rect(558,123,5,2,0xe8af69);rect(610,123,5,2,0xe8af69)
  for _,u in ipairs{535,619} do
    local span=u==535 and 21 or 9
    frame(u,53,span,72,0x8f583a,0xdba562,0x502d23)
    for x=u+3,u+span-4,4 do rect(x,55,1,66,0x67422d) end
    rect(u+1,63,span-2,3,0xb57a42);rect(u+1,109,span-2,3,0x6a402a)
  end
  -- Service window, two loose balls and a conspicuous empty shelf when one is borrowed.
  frame(640,53,50,42,0x825330,0xc18d4c);rect(643,56,44,36,0x45332d)
  for j=0,2 do rect(647+j*12,58,9,13,0x8b8369);rect(648+j*12,59,7,4,0xaba679) end
  rect(643,71,44,3,0x9a6c42)
  fieldBall(647,76) -- the second ball sits at (673.5,83.5) until borrowed.
  frame(636,91,56,6,0xbd905b,0xe6c685);rect(639,97,52,2,0x523b2c)
  for _,x in ipairs{638,686} do rect(x,102,3,22,0x3c433c);rect(x+1,102,1,21,0xa5ac8b) end
  for _,v in ipairs{103,118} do frame(637,v,54,5,0x635242,0xc6ac79,0x4b3d36) end
  for x=647,677,8 do line(x,108,x+4,117,0x8d8265) end
  frame(522,32,183,10,0x7d472e,0xd49c5a)
  poly({511,31,531,9,691,9,714,31},0x3d3940)
  poly({515,30,533,11,689,11,708,30},0x98503c)
  for x=535,688,7 do
    local off=round((x-611)*.17)
    line(x,10,x+off,30,0x743d32,3);line(x+1,10,x+off+1,29,0xce7a50)
  end
  frame(511,29,204,6,0x854234,0xe09c60,0x542f26);frame(529,8,164,5,0xa26344,0xeab173)
  -- Three brass-mounted 11-pixel glyphs on the wall to the upper right of the jamb.
  local words={
    {'####...####','#..#...#..#','####...####','.....#..#..','###########','...##.##...','###.....###','####...####','#..#...#..#','#..#...#..#','####...####'},
    {'..#......#.','..#......#.','#####.#####','..#.....##.','.###....##.','#.#.#..#.#.','#.#...#..#.','..#..#...#.','..#......#.','..#....#.#.','..#.....##.'},
    {'.....#.....','###########','#.........#','..#######..','....#..#...','...#....#..','..######.#.','.....#.....','.#########.','.....#.....','###########'}}
  frame(626,35,57,17,0x76422f,0xf0c777,0xad6b42)
  for k,glyph in ipairs(words) do
    for v,row in ipairs(glyph) do for u=1,11 do
      if row:sub(u,u)=='#' then pixel(632+(k-1)*16+u,v+37,0xffebbe) end
    end end
  end
  for _,x in ipairs{629,679} do rect(x,43,2,2,0xffcf82) end
end

local function trackside()
  -- Cooler stepped seating under a striped sunshade; the red and ochre counters
  -- correspond to the west and east hoops. Four tile digits live in the room.
  poly({74,119,255,119,276,139,91,139},0x856a47)
  bleacher(82,70,167)
  for _,x in ipairs{69,259} do
    frame(x,38,5,86,0x5c5843,0xf7d79b,0x443832)
    frame(x-2,117,9,12,0x766454,0xd5b379)
  end
  poly({54,47,74,26,254,26,274,47},0x48372e)
  for i=0,11 do
    local l=75+i*15;local c=i%2==0 and 0xd1b477 or 0x50767d
    poly({l,27,l+15,27,57+(i+1)*18,46,57+i*18,46},c)
    rect(56+i*18,46,18,5,darker(c,.32));rect(56+i*18,46,18,1,lighter(c,.22))
  end
  rect(54,51,220,2,0x44352d);frame(73,23,183,5,0x94704b,0xe6be76)
  rect(81,53,165,15,0x535546)
  for x=81,244,6 do rect(x,56,2,11,0x687461) end
  for _,x in ipairs{198,251} do frame(x,55,6,72,0x5b4937,0xb79161) end
  frame(190,67,76,42,0xa47844,0xffcd78,0x653e2c)
  frame(193,70,70,35,0x47372e,0xdca55e,0x5b412f)
  for _,x in ipairs{196,232} do
    rect(x,73,27,28,0x2d2728);rect(x+1,74,25,3,x<220 and 0xc96c48 or 0xd6a752)
    rect(x+13,78,1,22,0x5c4840)
    rect(x+2,99,23,1,0x72604d)
  end
  rect(226,83,3,3,0xf1cc81);rect(226,91,3,3,0xf1cc81)
  rect(190,109,77,2,0x654133)
  frame(125,109,24,12,0x814738,0xd99365);arc(136,108,6,4,0x492f25,pi,pi*2,2)
  rect(128,113,18,2,0xe7b375);rect(151,111,5,10,0x476075);rect(152,109,3,2,0xe6d397)
  rect(152,114,3,4,0xb8c8b8)
  poly({86,98,97,98,99,117,89,116,85,108},0xe8c98c)
  rect(87,102,9,2,0xb65c3b);rect(89,112,9,1,0xb57d43)
end

-- 192 x 144 grid, exported at the same exact 2x as the campus master. It keeps
-- the two posts separate when the player walks behind them. Coordinates below
-- are native top-left anchors, consumed by CampusFieldPractice, not UI pixels.
local function fieldAtlas(posts)
  local saved=I; I={}
  for i,left in ipairs{113,575} do
    for v=0,115 do for u=0,79 do
      local c=posts[(193+v)*W+left+u+1]
      if c then pixel(u+80*(i-1),v,c) end
    end end
  end
  fieldBall(160,0)
  oval(167,19,7,2,0x43342b)
  local digits={'111101101101111','010110010010111','111001111100111','111001111001111','101101111001001','111100111001111','111100111101111','111001001001001','111101111101111','111101111001111'}
  for n,str in ipairs(digits) do
    for i=0,14 do if str:sub(i+1,i+1)=='1' then rect((n-1)*10+(i%3)*3,116+fl(i/3)*3,3,3,0xffdf9e) end end
  end
  frame(0,133,63,9,0x704a3c,0xd5af78,0x58311f)
  rect(2,135,59,5,0xa05e47)
  rect(21,135,21,5,0xc68c50);rect(24,135,15,5,0xffd372)
  for _,x in ipairs{11,20,42,51} do rect(x,137,1,2,0xf8d3a3) end
  rect(31,135,1,5,0xfff4ca)
  poly({68,132,74,132,72,136,72,142,70,142,70,136},0x432e23)
  rect(69,133,5,1,0xffffd2);rect(70,134,3,1,0xffffd2);rect(71,135,1,7,0xffffff)
  local rows={}
  for y=0,143 do
    local a={}
    for x=0,191 do local c=I[y*W+x+1];local s=c and string.char(c>>16,(c>>8)&255,c&255,255) or '\0\0\0\0';a[#a+1]=s..s end
    local row=table.concat(a);rows[#rows+1]=row..row
  end
  local full=Image(384,288,ColorMode.RGB);full.bytes=table.concat(rows)
  full:saveAs(app.fs.joinPath(app.fs.currentPath,'SchoolFieldPractice.png'))
  I=saved
end

local function athletic()
  begin('SchoolField',2109)
  layer('01  Campus beyond the fence')
  sky();rect(0,76,W,436,0x7e924e)
  for i=0,11 do local x=i*73-12; tree(x,rnd(36,60),rnd(26,47),forest) end
  for x=60,694,205 do
    rect(x,30,170,59,0xc4b38b);rect(x-4,27,178,6,0x80604b)
    for u=x+8,x+150,23 do rect(u,39,16,17,0x688576);rect(u+1,40,6,14,0xa4b6a0);rect(u+9,40,6,14,0xa4b6a0) end
  end
  for _,x in ipairs({6,68,142,229,270,505,571,635,704,765}) do tree(x,rnd(40,72),rnd(27,55),choose({forest,evergreen})) end
  rect(0,71,768,26,0x547054);rect(0,87,W,7,0x847252)
  for u=0,W,7 do rect(u,52,2,43,0x374f44);rect(u,55,1,38,0x879a70) end
  for u=3,W,63 do frame(u,46,6,51,0x4c6250,0xb6bc84) end
  rect(0,51,W,3,0x34483d);rect(0,50,W,1,0xb1ba84)
  for u=0,W,18 do spray(u,93,rnd(9,14),evergreen) end
  rect(0,99,W,35,0xad976f);rect(0,127,W,7,0x806342)
  for u=0,W,28 do line(u,99,u+4,128,0x907c58) end
  rect(0,128,W,3,0xdec383)
  layer('02  Terracotta track and school green')
  runningSurface()
  layer('03  Pavilion, canopy, grandstand and equipment room')
  for _,u in ipairs({285,408}) do
    wall(u,31,75,85);window(u+7,40,62,54,2)
  end
  rect(350,29,68,90,0x4c4838)
  rect(355,43,58,66,0x536654);rect(359,45,50,50,0x788c6e)
  rect(363,45,42,44,0xacb594);rect(370,58,27,28,0xead8ab)
  for _,u in ipairs({365,402}) do frame(u,46,4,42,0x816844) end
  poly({350,113,361,85,407,85,418,113},0x91704a)
  for j=0,5 do rect(358-j,87+j*5,52+2*j,2,0xd9b37a) end
  for _,u in ipairs({278,342,416,478}) do
    frame(u,33,12,84,0x80512e,0xc98e4b);frame(u-3,108,18,11,0x82755b,0xe7cd92)
  end
  frame(275,24,218,13,0x74422b,0xc4884c)
  poly({266,25,283,3,485,3,502,25},0x314638)
  for x=286,485,8 do line(x,5,x+(x-384)*.15,23,0x526c53,4);line(x,5,x+(x-384)*.15,23,0x779064) end
  frame(265,22,238,6,0x49604d,0x9aa466);frame(281,2,205,5,0x57684f,0x839163)
  clock(384,32,13)
  for j=0,2 do frame(345-4*j,111+j*6,78+8*j,8,0xb59a6e,0xeacc97) end
  for _,x in ipairs({307,461}) do pot(x,121,0x9a5733,11) end
  pennants(0,8,264,18);pennants(497,1,267,18)
  trackside();storageRoom()
  for _,x in ipairs({22,748}) do tree(x,75,43,evergreen) end
  -- Borders, sideline equipment and shallow cast shadows stay outside the lanes.
  layer('04  Shade and warm-up strip')
  for _,x in ipairs({12,755}) do
    for _,y in ipairs({148,173,211,247,323,379,417,446}) do spray(x+rnd(-3,4),y,rnd(10,18),forest) end
  end
  for _,x in ipairs({48,66,84,695,713}) do
    local v=x<100 and 171 or 170
    oval(x+3,v+1,10,3,0x745136)
    rect(x-7,v-2,15,3,0x85452d);poly({x-6,v-1,x-1,v-18,x+1,v-18,x+6,v-1},0xdd7743)
    rect(x-3,v-11,7,3,0xffe8b0);rect(x-7,v-3,14,1,0xf1924c)
  end
  for _,u in ipairs{37,730} do
    for j=0,3 do
      local v=252+j*33
      rect(u-10,v+3,25,4,0x627646)
      for _,a in ipairs{u-10,u+6} do
        rect(a-2,v+2,7,3,0x484035);rect(a-1,v+2,5,1,0xe5c993)
        rect(a,v-10,3,13,0x685034);rect(a,v-8,1,10,0xd7bd89)
      end
      rect(u-12,v-12,23,6,0x754430);rect(u-11,v-11,21,4,0xf9db99)
      for a=u-11,u+6,8 do rect(a,v-11,5,4,0xb75438) end
    end
  end
  for _,x in ipairs({30,83,140,574,679,740}) do
    for i=1,6 do spray(x+rnd(-18,20),471+rnd(-4,14),rnd(12,22),forest) end
  end
  for i=1,53 do local u=rnd(2,766);local y=rnd(462,510); rect(u,y,3,1,0xb2af5c);rect(u-1,y-1,2,1,0x5d763e) end
  railing(133,638,478)
  for _,x in ipairs({0,68,153,553,678,759}) do tree(x,526,rnd(38,66),forest) end
  for u=175,583,20 do spray(u,509+rnd(-3,6),rnd(11,24),choose({forest,evergreen})) end
  for _,x in ipairs{129,638} do
    poly({x-9,302,x+10,313,x+24,313,x+10,302},0x657443)
    oval(x+6,303,20,5,0x566238)
  end
  layer('05  Basket posts and double rims')
  basket(129,302,1);basket(638,302,-1)
  fieldAtlas(I)
  run()
end

local function studio()
  begin('ClubRoom',2511)
  layer('01  Cutaway and walnut')
  local room={39,8,725,8,765,105,765,458,735,499,257,499,161,499,31,499,2,454,2,106}
  poly(room,0x34231e)
  boards(19,746,164,455,11)
  for v=450,461 do for u=18,746 do if u<30 or u>737 or v>455 then I[v*W+u+1]=nil end end end
  sunlight(63,222,124,85,.42,.77);sunlight(65,331,125,81,.38,.57)
  sunlight(503,177,100,82,-.45,.32)
  for y=168,394 do
    local left=fl(59-.18*(y-168));local right=fl(625+.54*(y-168))
    for j=0,15 do 
      local q=y*W+left+j+1;local k=y*W+right-j+1
      if I[q] then I[q]=darker(I[q],.34-.02*j) end
      if I[k] then I[k]=darker(I[k],.4-.022*j) end
    end
  end
  layer('02  Plaster, timber and windows')
  wall(57,24,571,148)
  poly({3,107,39,9,58,28,58,165,19,370,19,391,3,391},0x54351f)
  poly({16,110,52,28,56,31,56,164,19,358},0xc6a481)
  line(52,162,18,353,0x6e472e,4);line(52,158,18,349,0xac7950,2)
  sideGlass(20,186,24,93,-2.12)
  poly({626,27,711,27,752,113,752,390,743,390,626,159},0xc9a783)
  for j=0,23 do
    local u=632+rnd(0,76);local v=rnd(36,153);rect(u,v,rnd(2,5),1,0xc3a078)
  end
  line(623,154,741,384,0x715034,6);line(623,158,741,388,0x473025,4)
  line(624,154,742,384,0xc29868)
  -- The right wall's actual room edge runs (623,154) to (741,384).
  -- Both top rails and both sills therefore rise 230 px per 118 px.
  sideGlass(664,62,37,99,230/118)
  sideGlass(709,150,37,99,230/118)
  frame(39,8,688,19,0x593923,0x845435)
  frame(45,17,678,12,0x654027,0x99643c)
  for i=0,16 do
    line(39+i,10,1+i,107,({0x362521,0x553724,0x77482c,0x805034})[1+min(3,fl(i/5))]);
    line(710+i,11,750+i,107,({0x392421,0x5a3624,0x6d452e,0x533422})[1+min(3,fl(i/5))])
  end
  frame(1,103,17,291,0x684128,0x906143);frame(750,103,17,291,0x634026,0x936440)
  for _,u in ipairs({55,253,394,619}) do frame(u,28,7,141,0x6d472e,0x9a6741) end
  layer('03  Pinned mementoes')
  clock(575,67,15)
  -- The adjacent notice board, whiteboard, table, work tools and lamps are scene objects.
  pennants(139,37,116,7);pennants(544,30,78,5)
  for i=0,2 do
    local u=157+29*i;local v=70+fl(6*sin(i*2))
    rect(u+2,v+2,22,23,0xaa7b54);rect(u,v,22,23,0xf8e4b4)
    rect(u+2,v+3,18,15,({0x89aaaa,0x977055,0x9e7958})[i+1])
    local c=({0x637348,0xd0a970,0x4b7661})[i+1]
    poly({u+2,v+14,u+7,v+8,u+11,v+12,u+15,v+9,u+19,v+13,u+19,v+18,u+2,v+18},c)
    oval(u+13,v+7,2,2,0xf4d183);rect(u+8,v-2,6,4,0xcc7c4d)
  end
  layer('04  Threshold at original club exit')
  poly({1,384,43,418,43,456,162,456,162,498,31,498,1,456},0x482f24)
  poly({724,416,765,384,765,457,735,498,256,498,256,457,678,457,685,448,724,448},0x452e20)
  parapet(28,163,453);parapet(256,689,453);parapet(679,739,446)
  for _,a in ipairs({28,256}) do rect(a,473,a==28 and 134 or 430,6,0x2d201c) end
  line(3,387,35,416,0x835837,9);line(756,387,725,416,0x835837,9)
  frame(29,416,15,49,0x69472b);frame(724,416,15,39,0x69472b)
  -- The front wall turns inward at the exit; both cheek walls share the
  -- parapet's cap and foot. Keep the approach clear above v=389 and the
  -- door passage centred at u=208 (collision spans u=176..240).
  rect(148,453,123,46,0x452e20)
  for _,right in ipairs{false,true} do
    local function face(a,b,y,h,c)
      rect(right and (416-b) or a,y,b-a+1,h,c)
    end
    for y=393,457 do
      local x=147-fl((y-393)*6/64)
      face(x,176,y,1,0x402920)
      face(x+1,173,y,1,0x794d30)
      face(x+3,171,y,1,0x916342)
      face(x+5,170,y,1,right and 0xc5a17c or 0xb48d67)
      face(x+2,x+2,y,1,0xb98855)
    end
    face(148,165,400,3,0xa17a55)
    for y=430,454 do
      local x=147-fl((y-393)*6/64)
      face(x+4,171,y,1,0x70472d)
      face(x+5,x+5,y,1,0x956641)
      if y<436 then face(x+4,171,y,1,({0x42251c,0xb58050,0x875635,0x875635,0x5c3923,0x42251c})[y-429]) end
    end
    face(154,154,436,17,0x503023)
    face(155,155,436,17,0x956641)
    face(141,174,455,24,0x372527)
    face(141,174,473,6,0x2d201c)
    face(141,174,453,13,0x392523)
    face(141,174,454,10,0x684631)
    face(141,174,454,1,0xb08054)
    face(141,174,457,2,0x8e6243)
    local endX=right and 259 or 140
    frame(endX,450,18,19,0x75482c,0xb38252,0x51321e)
    frame(endX+3,453,12,11,0x8e603a,0xd4a566,0x694026)
  end
  -- Recessed lintel and casing. The threshold ends flush with the cutaway.
  frame(146,389,125,11,0x744829,0xb68756,0x52311d)
  rect(148,393,121,2,0x946340)
  frame(166,397,85,89,0x56361f,0x94613b,0x35221f)
  frame(171,399,75,86,0x44291c,0x935b38,0x2e1c1c)
  frame(176,402,65,81,0x546b53,0x879159)
  frame(186,409,45,31,0x75432a,0x4b3021,0xb6814b)
  rect(190,413,37,23,0xeabe87);rect(190,413,37,5,0xcd8b55)
  line(211,414,192,433,0xe3e7c4,2);line(218,414,197,435,0xd8e8cf)
  rect(207,411,3,27,0x643e26);rect(188,423,41,3,0x643e26)
  frame(185,447,45,29,0x476550,0x5d3620,0x879159)
  for u=192,226,8 do rect(u,450,1,23,0x3b5541) end
  oval(231,448,5,5,dark);oval(231,447,4,4,0xc6974c);rect(229,445,4,2,0xffdfa0)
  frame(164,482,89,6,0x956039,0xd9a264,0x4f311c)
  frame(169,488,79,10,0x526343,0xa3a75b,0x344226)
  rect(175,492,67,1,0x88954e)
  run()
end

-- Default rebuilds all annex masters. --script-param only=Floors bakes only 1F + 2F.
local only=app.params.only
if not only or only=='Floors' or only=='SchoolCorridor' then corridor() end
if not only or only=='Floors' or only=='SchoolUpperCorridor' then upperCorridor() end
if not only or only=='SchoolField' then athletic() end
if not only or only=='ClubRoom' then studio() end
