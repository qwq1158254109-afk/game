
-- Material pass on existing Club art; independent layer, original alpha frozen.
local fs,px=app.fs,app.pixelColor
local source,out=app.params.source,app.params.output
local artRef,img
local function rgb(c) return px.rgba(c>>16,(c>>8)&255,c&255,255) end
local function flat(s)
  local t=Image(s.width,s.height,ColorMode.RGB)
  t:drawSprite(s,1,Point(0,0))
  return t
end
local function mark(x,y,c)
  if x>=0 and y>=0 and x<img.width and y<img.height and px.rgbaA(artRef:getPixel(x,y))==255 then
    img:drawPixel(x,y,rgb(c))
  end
end
local function r(x,y,w,h,c)
  for j=y,y+h-1 do for i=x,x+w-1 do mark(i,j,c) end end
end
local function line(x,y,u,v,c)
  local n=math.max(math.abs(u-x),math.abs(v-y),1)
  for i=0,n do mark(math.floor(x+(u-x)*i/n+.5),math.floor(y+(v-y)*i/n+.5),c) end
end
local function poly(a,c)
  for y=0,img.height-1 do
    local xs={}
    for n=1,#a,2 do
      local m=n+2<=#a and n+2 or 1
      local x0,y0,x1,y1=a[n],a[n+1],a[m],a[m+1]
      if (y0<=y and y<y1) or (y1<=y and y<y0) then xs[#xs+1]=x0+(y-y0)*(x1-x0)/(y1-y0) end
    end
    table.sort(xs)
    for n=1,#xs,2 do
      local l,h=math.ceil(xs[n]),math.floor(xs[n+1] or xs[n])
      r(l,y,h-l+1,1,c)
    end
  end
end
local function patch(file,w,h,draw)
  local s=app.open(fs.joinPath(source,file..".aseprite"));assert(s,file)
  artRef=flat(s)
  local layer=s:newLayer()
  layer.name="Material: bevels, grain and cloth"
  local cel=s:newCel(layer,1,Image(s.width,s.height,ColorMode.RGB),Point(0,0))
  img=cel.image
  draw()
  local n=fs.fileName(file)
  s:saveAs(fs.joinPath(out,n..".aseprite"))
  s:saveCopyAs(fs.joinPath(out,n.."-grid.png"))
  local texture=flat(s)
  local big=Sprite(w,h,ColorMode.RGB);local bigImage=Image(w,h,ColorMode.RGB)
  for y=0,h-1 do for x=0,w-1 do bigImage:drawPixel(x,y,texture:getPixel(x//2,y//2)) end end
  big.layers[1]:cel(1).image=bigImage
  big:saveCopyAs(fs.joinPath(out,n..".png"));big:close();s:close()
end
local function woodGrain(x,y,n,s,d,l)
  r(x,y,n,1,d);r(x+s,y-1,math.max(2,n//4),1,d)
  r(x+n//3,y+2,math.max(3,n//2),1,l)
  r(x+n+5,y+1,math.max(2,n//5),1,d)
end
local baseDark,rail,bevel,glint=0x6e4633,0x865839,0xb08052,0xe2b981
local function tableLong()
  -- Five ash boards, different slopes of colour and a chamfer, not repeated noise.
  local bands={
    {7,16,0xc4975f,0xb48551,0xd2a76b,{{76,11,20},{128,10,26},{187,12,18}}},
    {19,32,0xbc8b54,0xab7a48,0xd1a166,{{58,23,21},{91,27,32},{168,23,23},{208,29,15}}},
    {35,50,0xc69b62,0xb88a51,0xd7aa70,{{24,42,29},{88,39,22},{124,46,24},{183,43,20},{217,38,10}}},
    {53,63,0xb78953,0xa87947,0xc89960,{{28,57,17},{67,60,26},{121,56,18},{167,59,24},{218,56,8}}},
    {66,77,0xc08f58,0xaf7e4b,0xd4a46b,{{25,71,27},{86,69,22},{127,72,18},{164,69,22},{203,73,14}}}
  }
  for j,b in ipairs(bands) do
    local lo,hi=b[1],b[2]
    for y=lo,hi-1 do
      local edge=14-math.floor((y-3)*10/76+.5)
      for x=edge+1,244-edge-1 do
        -- Leave the club leaflet and its shadow in the existing detail layer.
        if not(y>=19 and y<=31 and x>=29 and x<=52) then
          local lightLimit=36+math.floor(y*.86)
          local bias=(x<lightLimit and 6 or (x>213 and -3 or 0))
          local value=b[3]
          mark(x,y,((value>>16)+bias)<<16 | (((value>>8)&255)+bias)<<8 | ((value&255)+bias))
        end
      end
    end
    for _,g in ipairs(b[6]) do woodGrain(g[1],g[2],g[3],g[3]//3,b[4],b[5]) end
  end
  -- Board breaks interrupted at knots, left-to-right tapered tails.
  for _,g in ipairs{{82,7,15},{58,20,31},{138,20,30},{103,35,48},{183,35,47},{57,53,62},{150,53,62},{105,66,75},{194,66,75}} do
    line(g[1],g[2],g[1]-1,g[3],0xa47549)
    line(g[1]+1,g[2],g[1],g[3],0xd1a56e)
  end
  for _,k in ipairs{{73,28},{164,42},{116,69}} do
    local x,y=k[1],k[2]
    r(x-6,y-1,7,1,0xb0804e);r(x-3,y,8,1,0xa77649);r(x,y+1,6,1,0xa17245)
    r(x+2,y+2,8,1,0xd6a66c)
  end
  -- A lit eased edge, dark underside and a highlighted nearest leg.
  r(6,77,233,1,bevel);r(7,78,224,1,glint)
  r(10,79,226,1,0xc79863);r(8,83,229,1,0x9d6d46)
  r(8,85,229,1,baseDark);r(13,88,218,1,rail)
  r(13,92,219,1,0xa37149)
  r(10,91,2,21,0xbf8e60);r(17,89,2,26,0x74503a)
  r(228,94,2,20,0xa7754c);r(233,92,2,23,0x684432)
end
local function coffee()
  local fills={0xb58a5b,0xc29462,0xb78b58}
  for j,y in ipairs{8,19,30} do
    local edge=11-j
    poly({edge,y,80-edge,y,77-edge,y+10,edge-2,y+10},fills[j])
    woodGrain(edge+8,y+4,9+j*4,5,0xa87b52,0xd3a470)
    woodGrain(44,y+6,10,4,0xae8053,0xc79a68)
  end
  poly({9,8,24,8,37,23,19,26,6,20},0xc99f6b)
  r(9,37,62,1,0xe2b983);r(8,38,64,1,0xc59461)
  r(8,42,64,2,0x825436);r(11,48,57,1,0x754934)
  r(8,49,2,10,0xc0915c);r(68,50,2,9,0xae7d50)
end
local function cabinet()
  local left,top=4,5
  poly({7,6,106,6,105,17,4,17},0xbd915e)
  poly({7,6,35,6,48,16,5,16},0xd1a876)
  woodGrain(15,10,20,6,0xb58555,0xd7aa74);woodGrain(59,12,21,8,0xab794f,0xca9b66)
  r(6,17,101,1,0xe0b780);r(6,19,102,2,0x7a523a)
  for i=0,2 do
    local x=11+i*31
    local rim=i==0 and 0xcf9d64 or 0xb68b5d
    r(x,30,24,1,rim);r(x,31,2,31,rim)
    r(x+22,31,2,32,0x926342);r(x,63,24,1,0x835a40)
    woodGrain(x+3+i*2,39+i*2,10-i,4,0xa8754a,0xcfa06a)
    woodGrain(x+7-i,52+i,8,3,0xb18355,0xd1a370)
    r(x+17,42,3,1,0xe7bc81);r(x+19,43,1,3,0x956744)
  end
  r(6,69,99,2,0x81583c)
end
local function sofa()
  -- Two curved cloth surfaces: broad facing tone, cool seam and compressed seat.
  local inky,shadow,fold=0x536147,0x647653,0x6c805a
  local light,mid=0x9fae83,0x899d72
  for _,cx in ipairs{18,67} do
    local bias=cx==18 and 0xa4ad80 or 0x96a478
    poly({cx+2,15,cx+41,15,cx+45,18,cx+45,43,cx+42,47,cx+1,47,cx-2,44,cx-2,21},shadow)
    poly({cx+3,15,cx+41,15,cx+44,19,cx+44,39,cx+40,42,cx+1,42,cx-1,38,cx-1,22},mid)
    poly({cx+5,16,cx+39,16,cx+42,20,cx+42,29,cx+35,33,cx+2,33,cx+1,24},bias)
    line(cx+4,17,cx+38,17,0xb0b388);line(cx+1,21,cx,36,0xa7af83)
    line(cx+4,42,cx+41,42,fold);r(cx+5,46,35,1,inky)
    for _,o in ipairs{{7,21,2},{17,22,2},{26,23,1},{11,27,1},{31,26,2},{36,24,1},{21,30,2},{8,36,2},{24,36,1},{33,34,2}} do
      r(cx+o[1],o[2],o[3],1,cx==18 and 0x98a477 or 0x8d9d73)
    end
  end
  for _,cx in ipairs{18,67} do
    poly({cx+1,48,cx+42,48,cx+47,56,cx+47,68,cx+44,72,cx-3,72,cx-4,67,cx-2,55},shadow)
    poly({cx+2,49,cx+41,49,cx+45,57,cx+45,64,cx+43,67,cx-2,67,cx-3,63,cx,55},mid)
    poly({cx+3,49,cx+40,49,cx+43,54,cx+43,59,cx+40,62,cx+0,62,cx-1,57},light)
    line(cx,63,cx+42,63,0x95a478)
    r(cx,69,43,1,fold);r(cx+1,71,43,1,inky)
    for _,o in ipairs{{3,54},{10,52},{15,58},{25,54},{32,53},{37,57},{28,59}} do
      r(cx+o[1],o[2],2,1,0x9dac83)
    end
  end
  -- One softly worn rust cushion, placed against the right arm; a brief accent.
  poly({95,30,107,28,110,31,111,45,107,49,95,50,92,46,92,34},0x6c5948)
  poly({94,30,106,28,109,31,110,42,107,46,95,48,93,45,92,34},0xb57958)
  poly({95,31,105,29,108,32,108,39,105,42,95,45,94,41},0xc4926b)
  line(95,31,105,30,0xd7a47a);line(95,46,106,44,0x996548)
  r(97,35,4,1,0xc59972);r(100,38,4,1,0xc59a70)
  r(7,34,8,2,0xbd905f);r(8,36,8,9,0xab764c);r(7,47,9,1,0xd7ac75)
  r(115,32,11,2,0xb18759);r(118,35,7,10,0x9e6e49);r(116,47,9,1,0xcd9f68)
end
local function chair(rear)
  local light,mid,dark=0xa6b084,0x8ba077,0x657757
  poly({11,13,31,13,34,15,34,29,31,32,12,32,10,29,10,17},mid)
  poly({12,14,30,14,32,16,32,23,28,26,12,26,11,21},light)
  line(13,15,29,15,0xb4b58b);line(12,17,12,26,0xaeb78c)
  r(14,20,2,1,0xa0ac84);r(20,20,3,1,0x97ab80);r(24,24,2,1,0x98a77a)
  if rear then
    r(12,30,21,1,0x738761);r(13,31,19,1,dark)
    r(10,32,24,1,0xab9c7c);r(10,34,25,1,0x615a49)
    r(11,32,1,1,0xd6c2a0);r(32,32,1,1,0xc4b394)
    r(10,44,22,1,0x837663)
  else
    poly({10,39,34,39,35,43,33,45,11,45,9,43},mid)
    line(11,39,33,39,light);r(11,43,22,1,0x7f946b);r(11,45,22,1,dark)
  end
  r(4,37,1,17,0xb3a184);r(4,55,1,8,0x948168)
  r(37,41,1,15,0x938471);r(36,61,1,4,0x8f806a)
end
patch("CampusClubTable",491,241,tableLong)
patch("CampusClubChair-Front",93,150,function() chair(false) end)
patch("CampusClubChair-Rear",93,150,function() chair(true) end)
patch("facilities/ClubFinal_CoffeeTable",161,134,coffee)
patch("facilities/ClubFinal_LowCabinet",228,158,cabinet)
patch("facilities/ClubFinal_Sofa",265,184,sofa)

patch("facilities/ClubFinal_MetalShelf",189,299,function()
  local iron,edge,edgeLit=0x65685f,0x97988b,0xc2ba9f
  for _,y in ipairs{35,72,108,142} do
    r(12,y-1,70,1,edgeLit);r(13,y+1,70,1,0x4b5149)
    r(14,y+2,68,2,0x626457)
    for _,x in ipairs{10,81} do r(x,y,2,1,0xb3a68e);r(x,y+1,1,1,iron) end
  end
  line(7,37,7,135,edge);line(8,37,8,136,edgeLit);line(84,38,84,138,edge)
  for _,p in ipairs{{21,25,17},{54,29,20},{21,101,14},{53,133,19}} do r(p[1],p[2],p[3],1,0x888a7c) end
end)
patch("facilities/ClubFinal_StandingFan",112,175,function()
  -- Cage catches the window on the upper-left arc; rear grille stays cool.
  line(12,14,17,9,0xbcc5b2);line(17,9,27,7,0xc7c9b4);line(27,7,35,10,0xadb9a7)
  line(36,33,30,40,0x506964);line(31,40,22,41,0x586e65)
  r(20,23,6,1,0x9fb5a4);r(26,23,6,1,0xaebca9);r(27,25,1,5,0xafb8a9)
  line(31,47,31,66,0xb8bfa9);r(32,49,2,10,0x94a691)
  r(22,74,15,1,0xa4ad98);r(38,77,7,1,0x5c7369)
end)