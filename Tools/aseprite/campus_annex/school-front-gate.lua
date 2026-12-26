-- Youth Cards | campus architecture, pixel master. Run Aseprite in this directory:
-- aseprite -b --script school-front-gate.lua    Native 768 x 512; PNG is exact 2x, 64 PPU.
-- Grid (u,v) = (384+32*worldX,256-32*worldY). SchoolFrontGate native pivot. No actor or event baked in.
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
local function run()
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

-- SchoolFrontGate: campus exterior. Original scene anchors are native picture
-- coordinates; none of the cast shadows, coping or rails are new colliders.
begin("SchoolFrontGate",12619)
local ink,oak,oakHi,oakDim=0x392523,0x885536,0xd5a060,0x543426

-- Reuse the campus tree silhouettes, value ramps and stepped leaf clusters.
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

-- Low contrast masonry with separate wear on the exposed edge, not a wood floor.
local function slab(x,y,w,h,c,d,seed)
  rect(x,y,w,h,c)
  rect(x+1,y,w-2,1,lighter(c,d))
  rect(x,y+1,1,h-1,lighter(c,d*.49))
  rect(x+2,y+h-1,w-3,1,darker(c,.08))
  if seed%4==0 then rect(x+2,y,min(7,w-4),1,c) end
  for k=1,math.min(4,fl(w/7)) do
    local u,v=x+rnd(2,w-5),y+rnd(3,h-3)
    rect(u,v,rnd(1,3),1,k%2==0 and darker(c,.13) or lighter(c,.12))
    if seed%3==0 and k==1 then pixel(u+1,v+1,lighter(c,.15)) end
  end
end
layer("01  Courtyard stone | warm centreline")
local stone={0x978570,0x988571,0x9c8974,0x96836f,0x91806f,0x9b8670,0x95816d}
rect(0,0,W,H,0x786654)
for y=120,479,16 do
  for x=(y%32==8 and -19 or 0),767,38 do
    slab(x,y,37,15,choose(stone),.14,rnd(1,20))
  end
end
-- The centre walk widens toward the two existing stone gateposts. Slanted
-- edge courses and a dark binder distinguish it even in a monochrome view.
local function edge(y) return 320-round((y-118)*29/350),445+round((y-118)*32/350) end
local path={0xc69f6d,0xc9a776,0xc29e6e,0xc59f71,0xcba476,0xc39c6c}
for j=0,19 do
  local a=155+j*16
  local col={};for k=0,4 do col[k]=choose(path) end
  for y=a,min(a+15,472) do
    local l,r=edge(y); local dy=y-a
    rect(l-3,y,r-l+7,1,0x70503d)
    rect(l-2,y,r-l+5,1,0xa86545)
    rect(l-2,y,2,1,0xd39a64);rect(r+1,y,2,1,0x8c5037)
    rect(l+7,y,r-l-13,1,0x987554)
    for _,x in ipairs{l+1,r-6} do
      if dy==0 then rect(x-1,y,7,1,0x754532)
      elseif dy==1 then rect(x-1,y,7,1,0xd48e54)
      else rect(x,y,5,1,j%3==1 and 0xa65f40 or 0xb26b46) end
    end
    for k=0,4 do
      local offset=j%2==1 and .5 or 0
      local x=l+8+round((r-l-15)*(k-offset)*.25)
      local nextx=l+8+round((r-l-15)*(k+1-offset)*.25)
      local u,v=max(l+8,x),min(r-7,nextx-1)
      if v>u and dy>0 then
        local c=col[k]
        rect(u,y,v-u,1,dy==1 and lighter(c,.28) or (dy==15 and darker(c,.09) or c))
        pixel(u,y,lighter(c,.13))
        if dy>3 and dy<14 and v-u>10 and rnd(1,4)==1 then
          rect(rnd(u+3,v-4),y,rnd(1,3),1,choose({lighter(c,.16),darker(c,.11)}))
        end
      end
    end
  end
end
-- The street and kerb still start on the same two scan lines.
rect(0,473,768,39,0x62595b)
for n=1,455 do rect(rnd(0,767),rnd(480,511),rnd(1,4),1,choose({0x574f55,0x736767,0x675b5c})) end
rect(0,473,768,7,0x463638)
for x=-4,767,37 do
  rect(x,473,36,5,0xa98e71);rect(x,473,36,1,0xe1bf8a)
  rect(x,476,36,2,0x806854)
end
for x=31,739,102 do rect(x,500,49,2,0xd4ba89) end
local ground=I

-- Selected contact and canopy shapes follow the upper-left sun. The mask
-- takes the strongest tone once, leaving the paving seams visible through it.
layer("02  Sun and cut leaf shadows")
local mask=I
local function canopy(x,y,r,depth)
  for j=1,10 do
    local a=j*.628
    local u,v=x+r*.64*cos(a),y+r*.32*sin(a)
    local q=rnd(round(r*.28),round(r*.42))
    oval(u,v,q,q*.45,depth)
    for i=1,9 do
      local f=i*.71
      local dx,dy=u+q*cos(f),v+q*.49*sin(f)
      rect(dx,dy,rnd(3,7),rnd(2,4),depth)
      rect(dx-3,dy+1,3,1,depth)
    end
  end
  oval(x,y,r*.73,r*.31,depth)
  for i=1,fl(r*.92) do
    local a=rnd(1,628)*.01; local m=rnd(12,115)*.01
    local u,v=x+r*m*cos(a),y+.5*r*m*sin(a)
    local d=m>.94 and depth or 0
    rect(u,v,rnd(2,7),rnd(1,4),d);rect(u+2,v-1,rnd(1,4),1,d)
  end
end
-- Broken sunlight at the plaza edges only. Both central walking lanes stay clear.
for _,p in ipairs{{12,223,73},{41,263,83},{-8,306,61},{80,275,61},{17,388,102},
 {11,422,85},{102,412,54},{741,267,64},{772,308,85},{706,374,52},{773,407,97},
 {682,391,50},{719,427,66}} do canopy(p[1],p[2],p[3],22) end
for _,x in ipairs{63,705} do
  poly({x-54,185,x+49,185,x+68,198,x+65,204,x-41,204},32)
  poly({x-4,179,x+4,179,x+65,222,x+56,222},37)
  canopy(x+58,219,49,34)
  rect(x-55,194,114,5,50)
end
rect(0,133,W,12,18);rect(0,132,W,7,33);rect(0,132,W,3,55)
poly({301,149,460,134,487,153,493,169,309,169},34)
rect(292,163,185,3,51)
for _,x in ipairs{150,618} do
  poly({x-18,326,x+19,326,x+36,335,x-2,335},33)
  for _,k in ipairs{-14,15} do rect(x+k-2,329,8,3,56) end
  line(x-3,337,x+37,337,0,1)
end
poly({545,176,612,176,622,184,555,184},35)
for _,x in ipairs{533,584} do
  poly({x,173,x+5,173,x+23,181,x+17,181},41)
  rect(x-2,173,11,3,62)
end
for _,x in ipairs{301,451} do
  poly({x,461,x+16,461,x+50,479,x+25,479},39)
  rect(x-1,464,20,5,55)
end
for k,v in pairs(mask) do
  if v>0 then mask[k]=mix(ground[k],0x332a36,v*.01) else mask[k]=nil end
end
-- Tiny loose spring leaves break the long empty stretches of paving.
for _,pt in ipairs{{36,262},{102,216},{132,234},{209,183},{41,366},{83,403},{191,339},
  {627,214},{680,248},{724,309},{591,352},{654,405},{756,363}} do
  for i=1,rnd(2,4) do
    local x=pt[1]+rnd(-12,11); local y=pt[2]+rnd(-7,6)
    local c=choose({0xb7aa62,0xa69a50,0xc38945,0x87944e})
    rect(x+1,y+2,4,1,0x675338);rect(x,y+1,4,1,c);rect(x+2,y,3,1,lighter(c,.22))
  end
end

layer("03  Plaster | stone plinth | terracotta eaves")
rect(0,0,W,134,ink)
rect(0,24,W,101,0xd4b48e)
for y=31,110,15 do
  for x=(y%2==1 and -23 or 0),767,47 do
    rect(x,y,46,14,choose({0xd5b58f,0xd4b48e,0xd2b08a,0xd4b48e}))
    rect(x+46,y+1,1,14,0xc5a079);rect(x,y+14,47,1,0xc7a57f)
    for i=1,4 do rect(x+rnd(1,42),y+rnd(2,12),rnd(1,3),1,choose({0xe4c298,0xc5a079})) end
  end
end
rect(0,103,W,30,0x84533d)
for y=109,129,7 do
  for x=(y%2==1 and -15 or 0),767,31 do
    local c=choose({0x995a40,0x8b5039,0x96533a,0x9a573d})
    rect(x,y,30,6,c);rect(x+1,y,28,1,lighter(c,.19))
    rect(x+30,y,1,7,0x714533);rect(x,y+6,30,1,0x754333)
  end
end
rect(0,102,W,7,0x623e2e);rect(0,103,W,3,0xbe9061);rect(0,103,W,1,0xe0b681)
rect(0,129,W,5,0x563927);rect(0,129,W,1,0x815037)
-- The outside faces of the four structural piers reflect warm light.
for _,x in ipairs{12,181,576,745} do
  rect(x+7,28,9,101,0xb18e6c)
  rect(x+7,103,9,26,0x72402e)
  frame(x,26,10,105,0x925b37,0xc38a55,0x623620)
  rect(x+3,30,2,83,0xa36b41)
  frame(x-2,118,14,15,0x8c7359,0xc2a271,0x6a4c35)
end
rect(0,22,W,6,0x4a2c21);rect(0,28,W,5,0x997557);rect(0,33,W,3,0xb89776)
rect(0,18,W,7,0x865233);rect(0,18,W,1,0xe1a55b);rect(0,23,W,2,0x633c27)
for x=0,767,24 do
  rect(x+3,26,7,6,0x77563b);rect(x+2,23,6,7,0x3c2a22);rect(x+3,23,4,5,0x9b6036)
end
rect(0,0,W,17,0xa9573a)
for x=-12,782,8 do
  local dx=clamp(round((x-384)*.044),-10,10)
  line(x,-3,x+dx,15,0x6d3a2f,3)
  line(x+1,-2,x+dx+1,14,0x854332)
  line(x+3,-2,x+dx+3,14,0xcf7548)
end
rect(0,0,W,2,0x7d3e2e);rect(0,8,W,1,0x874631);rect(0,9,W,1,0xbf6d45)
rect(0,15,W,1,0xf1a459);rect(0,16,W,1,0x814834);rect(0,17,W,1,ink)

layer("04  Window glass and walnut mullions")
local function outsideWindow(x)
  rect(x+2,51,64,49,0xa48160)
  frame(x,48,63,50,0x805432,0xbb8658,0x4d3020)
  frame(x+3,51,57,44,0x543c29,0x473426,0xa66e42)
  rect(x+5,53,53,40,0x93bbbc);rect(x+5,53,53,4,0x73979f)
  rect(x+5,59,53,10,0xa8c5be);rect(x+5,69,53,24,0xbfd2be)
  rect(x+5,82,53,11,0xe6deb2)
  for u=x+5,x+54,9 do
    local v=rnd(73,83)
    rect(u,v,min(x+58-u,9),93-v,0x9baa72)
    rect(u+2,v-2,min(4,x+56-u),4,0xb4bd83)
    rect(u+1,v+4,min(8,x+57-u),89-v,0x7e9d64)
  end
  line(x+23,55,x+6,73,0xf6efcc,3);line(x+28,55,x+7,77,0xeaf0cd)
  line(x+53,55,x+36,72,0xe2e9ca,2)
  frame(x+29,51,5,44,oak,0xc78f55,0x563923)
  frame(x+3,66,57,5,0x925b35,0xc88b50,0x67432e)
  rect(x,99,68,4,0x9a6846)
  frame(x-2,96,67,6,0x945a32,0xe3a869,0x6e422c)
end
for _,x in ipairs{87,220,496,629} do outsideWindow(x) end

layer("05  Teaching hall | original threshold and stair")
-- Original central block x=324..443 and first/last step y=126..164.
poly({311,124,456,124,477,165,291,165},0x473129)
for k=0,5 do
  local x=310-3*k;local y=126+6*k;local w=148+6*k
  local c=k%2==0 and 0xb18961 or 0xb58e64
  rect(x,y,w,6,0x704b35);rect(x,y,w,4,c)
  rect(x+1,y+3,w-2,1,0xe8be7d);rect(x+1,y+4,w-2,1,0x825337)
  for u=x+8+(k%2)*15,x+w-9,33 do
    rect(u,y,1,3,0x94724e);rect(u+1,y+1,3,1,0xcba375)
  end
  for _,u in ipairs{x+4,x+w-12} do rect(u,y+2,8,1,0xf4cc82);rect(u,y+4,8,1,0xb65d38) end
end
rect(292,162,184,3,0x64412e);rect(292,162,184,1,0x96603b)
rect(308,30,153,97,0x7b4c31);rect(310,31,147,95,0x5b3426)
frame(324,27,120,100,0x79452b,0xba824e,0x482b22)
rect(328,38,112,87,0x392523)
for _,x in ipairs{332,386} do
  frame(x,43,49,81,0x83502d,0xc28448,0x4c2a1e)
  for k=0,8 do rect(x+rnd(3,46),rnd(49,107),1,rnd(4,11),0x744329) end
  frame(x+4,47,41,42,0x4b3225,0x503222,0xc18749)
  rect(x+7,50,35,36,0x94b9ba);rect(x+7,50,35,6,0x63878b)
  rect(x+7,69,35,17,0xeec487);rect(x+7,66,35,5,0xbfd2be)
  rect(x+7,83,35,3,0xcb8950)
  line(x+29,53,x+8,74,0xffefbf,3);line(x+34,53,x+9,79,0xf6efcc)
  rect(x+7,63,35,3,0x523322);rect(x+7,63,35,1,0xb07741)
  rect(x+23,50,3,36,0x563323);rect(x+23,50,1,36,0xb67c40)
  frame(x+5,94,39,24,0x8a4e29,0x532d20,0xc38449)
  rect(x+8,97,33,18,0x784326)
  for j=0,2 do rect(x+15+j*9,97,1,18,0x633521);rect(x+16+j*9,97,1,18,0x925632) end
  local handle=x==332 and 371 or 393
  frame(handle-2,83,6,14,0x9e6231,0xe2ac53,0x6d3924)
  rect(handle,85,2,9,0xffd982);rect(handle,85,1,6,0xffecaa)
  rect(x+2,120,45,2,0xa57943)
end
frame(322,123,124,5,0x925b35,0xe3a869,0x573324)
for _,x in ipairs{304,446} do
  rect(x-1,33,17,103,ink)
  rect(x,34,14,101,0x9c774e);rect(x+1,34,11,100,0xcea478)
  rect(x+1,35,2,99,0xedc98c);rect(x+9,35,2,99,0xb8895e)
  for v=45,125,20 do rect(x,v,14,1,0x83583b);rect(x+1,v+1,9,1,0xe5bd89) end
  frame(x-2,121,19,15,0x917050,0xc89b6d,0x6e4b31)
  frame(x-3,120,21,5,0xb6885c,0xeab77e,0x70442e)
  frame(x-4,28,23,9,0xaf6e3c,0xf6bf75,0x653721)
  frame(x-1,36,17,6,0x975931,0xc28751,0x613b27)
end
frame(299,18,169,11,0x875633,0xe5a45e,0x5d3522)
rect(301,21,165,2,0xa96536)
-- The existing lintel names its destination. Match 11px signs on the corridor.
frame(329,26,110,17,0x74402d,0xe5b069,0xa9693a)
for _,x in ipairs{334,409} do
  rect(x,34,25,1,0xb8773f);rect(x+4,33,17,1,0xebbd76);rect(x+11,32,3,5,0xdb9b50)
end
local glyphs={
 {"..#..#.#...",".####..#...","..#.#..####","######.#..#","..#...#..#.",".####.##.#.","#..#.#.#.#.","..##.#..#..","####....#..","..#....#.#.",".##...#...#"},
 {".#..#...#..","..#..#.#...","###########","#.........#","..#######..","......##...",".....#.....","###########",".....#.....",".....#.....","...###....."},
 {".#...#.#.#.",".#....###..","####.######",".#...#.#.#.","###.#..#..#","#.##..#....","#.#.#######","..#..#..#..","..#...##...","..#..#..##.","..#.#.....#"}}
for k,g in ipairs(glyphs) do
  for j,row in ipairs(g) do for u=1,11 do
    if row:sub(u,u)=='#' then pixel(362+(k-1)*15+u,28+j,0xffebbe) end
  end end
end

layer("06  Original planting beds and canopy")
for _,x in ipairs{63,705} do
  frame(x-56,151,113,46,0xa96842,0xe2aa67,0x613a2a)
  frame(x-53,154,107,35,0x463f29,0x745335,0xbd8750)
  rect(x-51,155,103,31,0x456749)
  for j=-4,4 do spray(x+j*10,160+rnd(-1,2),9,evergreen) end
  for j=-4,4 do spray(x+j*10,178+rnd(-2,1),9,j%2==1 and forest or evergreen) end
  for h=1,12 do
    local u=x+rnd(-45,41);local v=rnd(171,184)
    rect(u,v,4,3,choose({0xf8c979,0xf29a67,0xf1dda1}))
    rect(u+1,v-1,2,5,0xf5cd79);pixel(u+1,v+1,0xb65c35)
  end
  frame(x-56,186,113,11,0x8c5036,0xd99158,0x623529)
  rect(x-55,189,111,2,0xb46b42)
  for u=x-33,x+52,23 do rect(u,187,1,9,0x6b412e);rect(u+1,188,1,7,0xb2764b) end
  oval(x+2,181,10,3,0x3e412b)
  line(x-2,152,x-2,180,0x462f28,6)
  rect(x-1,164,2,16,0x9e7041)
  tree(x,137,43,forest)
end
-- Reuse the existing corridor three-colour notices; front edge remains y=155.
layer("07  Notice board and bench slats")
for _,x in ipairs{533,584} do
  frame(x,142,5,33,0x8b5833,0xd59a5b,0x64341f)
  frame(x-2,169,9,6,0x8b735a,0xd4b381,0x563927)
end
rect(526,116,73,42,0x613829)
frame(524,113,73,43,0x98613b,0xe3a055)
frame(528,117,65,34,0x8a603d,0x5a3b27,0xb68055)
for i,t in ipairs{{531,120,16,25,0xf4d699},{552,121,15,20,0xafc594},{573,119,16,23,0xd88a6e}} do
  local x,y,w,h,c=table.unpack(t)
  rect(x+1,y+2,w,h,0x633f29);rect(x,y,w,h,c);rect(x+1,y,w-2,1,lighter(c,.39))
  rect(x+6,y,3,2,0xa2422c);pixel(x+6,y,0xe19c53)
  for v=4,h-3,3 do rect(x+2,y+v,rnd(4,w-4),1,darker(c,.4)) end
end
frame(523,111,75,5,0x8c4d2c,0xf2b45f,0x572e23)
for _,x in ipairs{150,618} do
  for _,u in ipairs{x-15,x+14} do
    rect(u-1,313,5,18,0x412f27);rect(u,315,3,14,0x654439);rect(u,324,1,5,0xac8253)
  end
  frame(x-19,311,40,6,0x995432,0xe8a858,0x714328)
  rect(x-18,313,37,1,0xbb6e3b)
  frame(x-19,318,40,8,0x995632,0xefb775,0x582f22)
  rect(x-18,321,38,1,0x5f3927);rect(x-18,322,38,1,0xd68947);rect(x-18,324,38,1,0x733f23)
  for _,u in ipairs{x-15,x+15} do pixel(u,313,0x532f24);pixel(u,320,0x754630) end
end

layer("08  South fence and bronze gateposts")
for _,ends in ipairs{{49,305},{461,719}} do
  local a,b=ends[1],ends[2]
  rect(a,456,b-a,18,0x492f23)
  for u=a+1,b-13,24 do
    rect(u,461,23,10,0x8d4d35);rect(u,461,23,2,0xb56e44)
    rect(u,466,23,1,0x663a2a);rect(u+11,461,1,5,0x663a2a)
  end
  frame(a,455,b-a,6,0xa36e44,0xe2a566,0x694329)
  rect(a,471,b-a,2,0x593324)
  for x=a+5,b-4,12 do
    rect(x-1,441,4,15,0x263d37);rect(x,441,2,14,0x617c61)
    rect(x,441,1,13,0x909a6e)
  end
  frame(a,442,b-a,5,0x486755,0x97a26c,0x344e44)
  for x=a+4,b-14,62 do
    frame(x-3,438,8,22,0x466350,0x829766,0x304b42)
    frame(x-5,436,12,6,0x925835,0xe9b06a,0x643822)
  end
end
for _,x in ipairs{301,451} do
  frame(x,414,18,54,0xb1835a,0xeac593,0x664127)
  rect(x+2,418,9,48,0xc79866);rect(x+13,417,3,50,0x8a5838)
  for y=423,459,9 do
    rect(x+1,y,15,1,0x83502e);rect(x+2,y+1,9,1,0xd8a66a)
  end
  frame(x-2,459,22,9,0x8d5a37,0xe2ac64,0x5d3924)
  frame(x-3,410,24,8,0xb87944,0xf6cb86,0x744227)
  rect(x-1,412,19,2,0xd89752)
  frame(x+5,421,8,23,0x6d3e26,0xddab60,0x56301f)
  rect(x+8,425,2,13,0xe1af63);rect(x+7,429,4,4,0xffdf91)
end
-- Corners outside the walk bounds: the same hedge trim as the field map.
for _,x in ipairs{0,17,36,729,746,765} do
  spray(x,454+rnd(-4,4),17,forest)
  spray(x,467+rnd(-3,3),13,evergreen)
end
run()
