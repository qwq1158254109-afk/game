-- HomeKeepsakes: authored directly on Aseprite's RGBA grid.
-- Run with the project root as working directory:
-- aseprite -b --script Tools/aseprite/home_keepsakes.lua
-- Output is staged outside Assets; publishing the PNG alone does not rebuild maps.
local dest=app.params["dest"] or "E:/Aseprite/aseprite-mcp/home_keepsakes_1213"
local atlas=Sprite(1024,768,ColorMode.RGB)
local canvas=Image(1024,768,ColorMode.RGB)
local layerCount=0
local C=app.pixelColor
local function rgba(c,a)
  return C.rgba((c>>16)&255,(c>>8)&255,c&255,a or 255)
end
local ox,oy,iw,ih,pen=0,0,0,0,nil
local function finish()
  if not pen then return end
  canvas:drawImage(pen, Point(ox*2,oy*2))
  atlas:newCel(atlas.layers[layerCount],1,pen,Point(ox*2,oy*2))
end
local function sheet(name,x,y,w,h)
  finish()
  layerCount=layerCount+1
  local layer
  if layerCount==1 then layer=atlas.layers[1];atlas:deleteCel(layer:cel(1))
  else layer=atlas:newLayer() end
  layer.name=name
  ox,oy,iw,ih=x,y,w,h
  pen=Image(w*2,h*2,ColorMode.RGB)
end

-- Brush spacing 2 source pixels; individual highlights can have half widths.
local function box(x,y,w,h,c,a)
  x=math.floor(x*2);y=math.floor(y*2);w=math.floor(w*2);h=math.floor(h*2)
  if w<=0 or h<=0 then return end
  local col=rgba(c,a)
  for yy=math.max(y,0),math.min(y+h-1,2*ih-1) do
    for xx=math.max(x,0),math.min(x+w-1,2*iw-1) do pen:drawPixel(xx,yy,col) end
  end
end
local function line(x,y,x2,y2,c,t,a)
  local len=math.max(1,math.abs(x2-x),math.abs(y2-y))
  for i=0,len do
    local f=i/len
    box(math.floor(x+(x2-x)*f+.5),math.floor(y+(y2-y)*f+.5),t or 1,t or 1,c,a)
  end
end
local function oval(cx,cy,w,h,c,a)
  for y=0,h-1 do
    local dy=(2*y+1-h)/h
    local dx=math.max(1,math.floor(w*math.sqrt(1-dy*dy)*.5+.45))
    box(cx-dx,cy-h*.5+y,2*dx,1,c,a)
  end
end
local function bevel(x,y,w,h,c,a)
  box(x+1,y,w-2,h,c,a);box(x,y+1,w,h-2,c,a)
end
local ink,shadow,bark,wood,oak,honey,butter=0x3c261f,0x573327,0x73432b,0x966039,0xb77643,0xd89856,0xf2be72
local paper,milk,linen,sand=0xfff7d8,0xf6e8be,0xe4c590,0xc09a67
local deep,spruce,sea,blue,mint,frost=0x223f42,0x365756,0x48776e,0x679888,0x96bdae,0xc8dfc8
local green,olive,leaf,tip=0x2b452d,0x4e6e35,0x88a947,0xc5cd67
local clay,red,coral,gold=0x873c2e,0xb95536,0xe17d49,0xf0ab44
local function woodFrame(x,y,w,h)
  bevel(x+2,y+3,w,h,0x34221c,91)
  bevel(x,y,w,h,ink);box(x+1,y+1,w-2,h-2,bark)
  box(x+1,y+1,w-3,2,honey);box(x+1,y+3,2,h-5,oak)
  box(x+w-3,y+3,1,h-5,wood);box(x+2,y+h-3,w-4,1,oak)
  box(x+4,y+3,w-8,h-7,shadow)
  box(x+4,y+4,w-8,h-8,linen)
  box(x+3,y+1,math.floor(w*.36),.5,butter)
  for _,p in ipairs({x+1,x+w-3}) do box(p,y+1,1,1,shadow);box(p,y+h-3,1,1,shadow) end
end
local function leafPair(x,y)
  line(x,y,x+1,y-5,green)
  line(x,y-3,x-4,y-6,green,2);line(x-3,y-6,x-1,y-4,leaf)
  line(x,y-1,x+4,y-4,olive,2);line(x+2,y-3,x+4,y-4,tip)
end
local function planter(x,y)
  oval(x+2,y+1,20,4,ink,98)
  bevel(x-7,y-8,14,9,ink);box(x-5,y-6,10,6,clay)
  box(x-5,y-6,8,5,red);box(x-4,y-5,2,4,coral)
  bevel(x-8,y-9,16,4,bark);box(x-7,y-8,14,2,coral);box(x-6,y-8,8,1,honey)
  for _,v in ipairs({{-3,-11},{5,-10},{-6,-8},{2,-14},{0,-9}}) do leafPair(x+v[1],y+v[2]) end
end
local function skyline(x,y,w,h,phase)
  local p=({
    {0x7eacb7,0xb0d2ca,0xffefc0,0x748f86,0x607c73,0x425f55,0xd5ded0},
    {0x707791,0xce8580,0xffcb85,0x796577,0x53495f,0x353448,0xffdc85},
    {0x283954,0x415773,0x7492a0,0x37445d,0x2c364b,0x18263a,0xf8ca70}
  })[phase]
  box(x,y,w,h,p[1]);box(x,y+h*.26,w,h*.74,p[2]);box(x,y+h*.51,w,h*.49,p[3])
  if phase==3 then
    for _,v in ipairs({{.11,.16},{.32,.12},{.57,.31},{.82,.10},{.94,.23}}) do box(x+v[1]*w,y+v[2]*h,1,1,milk) end
    oval(x+w*.71,y+h*.29,7,7,paper);oval(x+w*.72+1,y+h*.26,6,6,p[1])
  else
    oval(x+w*.67,y+h*.41,10,10,0xffe29a);oval(x+w*.67,y+h*.41,8,8,paper)
    for _,v in ipairs({{.1,.24,13},{.29,.38,15},{.78,.29,17},{.54,.2,8}}) do
      box(x+v[1]*w,y+v[2]*h,v[3],1,milk);box(x+v[1]*w+3,y+v[2]*h-1,v[3]*.4,1,milk)
    end
  end
  for j=0,9 do
    local ww=w/10
    local top=({.7,.59,.48,.68,.54,.67,.61,.67,.53,.51})[j+1]
    box(x+j*ww,y+top*h,ww+1,h*(1-top),p[4])
    box(x+j*ww+3,y+top*h-2,ww*.35,2,p[4])
  end
  local base=y+h
  for _,v in ipairs({{.00,20,12},{.15,16,9},{.26,20,11},{.48,17,7},{.62,23,10},{.82,22,9}}) do
    local xx=x+math.floor(w*v[1])
    box(xx,base-v[3],v[2],v[3],p[5])
    for i=0,2 do box(xx-1+i*2,base-v[3]-1-i,v[2]+2-4*i,1,p[6]) end
    for i=0,v[2]-5,5 do
      if (i+v[3])%3>0 then box(xx+i+2,base-v[3]+2,2,2,p[7]) end
    end
  end
  local pole=x+math.floor(w*.37)
  box(pole,base-23,1.5,23,p[6]);box(pole-4,base-21,10,1.5,p[6])
  for _,i in ipairs({-3,3}) do box(pole+i,base-22,1,3,p[6]) end
  for i=0,40 do
    local z=i/40
    box(pole+3+i,base-22+4*z*(1-z)*4-z*2,1,.5,p[6])
    box(pole-3-i,base-22+4*z*(1-z)*4+z*3,1,.5,p[6])
  end
end
local function curtain(right)
  local function p(x,y,w,h,col) box(right and 160-x-w or x,y,w,h,col) end
  for i=0,48 do
    local q=math.floor(i<31 and i*.44 or (48-i)*.72)
    local hi=40-q
    p(11+q*.25,7+i,hi-10-q*.25,1,deep)
    p(12+q*.25,7+i,hi-13-q*.25,1,spruce)
    p(12+q*.35,7+i,6,1,sea)
    p(13+q*.35,7+i,2,1,blue)
    p(20,7+i,math.max(2,hi-21),1,blue)
    p(21,7+i,math.max(2,4-q*.2),1,mint)
    p(29-q*.52,7+i,math.max(1,3-q*.12),1,sea)
    p(hi-5,7+i,3,1,mint);p(hi-2,7+i,1,1,frost)
    if i==8 or i==10 or i==43 or i==45 then p(13+q*.25,7+i,hi-14-q*.25,1,linen) end
  end
  p(14,36,16,4,bark);p(14,36,16,2,honey);p(15,36,6,1,milk)
  p(24,39,1,5,gold);p(23,43,3,3,honey);p(24,43,1,2,paper)
  for i=0,3 do p(12+7*i,52,6,4,spruce);p(13+7*i,52,5,3,blue);p(14+7*i,52,1,3,mint) end
end
for phase,key in ipairs({"Morning","Sunset","Night"}) do
  sheet("Bedroom / "..key,(phase-1)*160,0,160,60)
  woodFrame(20,4,120,52)
  skyline(24,9,112,41,phase)
  box(24,9,112,2,deep,109)
  for _,i in ipairs({50,78,106}) do
    box(i,8,4,43,shadow);box(i,8,2,43,wood);box(i,8,1,43,honey)
  end
  box(23,21,114,3,bark);box(23,21,114,1,honey)
  for _,i in ipairs({40,61,88,116}) do line(i,31,i+6,25,paper,1,80);line(i+3,31,i+9,25,paper,1,47) end
  bevel(13,50,134,7,ink);box(14,51,132,4,wood);box(15,51,129,2,honey);box(21,51,80,1,butter)
  bevel(6,3,148,4,bark);box(7,4,146,1,honey)
  for _,i in ipairs({5,154}) do oval(i,5,7,7,bark);oval(i-1,4,5,5,honey);box(i-2,3,2,1,paper) end
  curtain(false);curtain(true)
  for _,i in ipairs({14,21,28,35,124,131,138,145}) do box(i,2,3,6,spruce);box(i,3,2,4,mint) end
  planter(111,53)
  box(46,7,1,18,shadow);oval(46,26,7,6,clay);oval(46,25,5,4,gold);box(45,24,1,2,paper)
  box(46,29,1,3,ink);box(45,31,3,7,red);box(45,31,1,7,coral)
end

sheet("Living / rail-mounted print and family snapshots",0,64,124,48)
woodFrame(27,1,69,42)
box(32,6,59,30,0x9fbfb1);box(32,15,59,17,0xe4d8b2)
oval(73,16,9,9,0xffefbc)
for i=0,58 do
  local y=math.floor(18+3*math.sin(i*.14)+1.5*math.sin(i*.33))
  box(32+i,y,1,32-y,0x78a392)
  y=math.floor(23+3*math.sin(i*.16+1)+1.5*math.sin(i*.44+2))
  box(32+i,y,1,34-y,0x426e68)
end
box(32,28,59,8,blue);box(54,29,20,1,milk);box(53,31,10,1,linen);box(44,33,17,1,frost);box(67,34,6,1,paper)
local function cabin(x,y)
  box(x,y,10,6,milk);box(x+2,y+2,2,3,wood);box(x+7,y+2,1,2,bark)
  box(x-1,y,12,1,bark);box(x,y-2,10,2,red);box(x+2,y-3,7,1,coral)
end
cabin(47,23);cabin(60,22);cabin(71,24)
for _,v in ipairs({{34,29,6},{38,26,8},{42,28,4},{81,29,5},{88,27,8}}) do
  local x,y,k=table.unpack(v);box(x,y-3,1,8,shadow)
  for z=0,k do box(x-z*.5,y+z-k*1.6,z+1,3,green);box(x-z*.5,y+z-k*1.6,z*.33+1,2,olive) end
end
for _,x in ipairs({2,100}) do
  local y=x==2 and 9 or 16
  bevel(x+2,y+2,21,23,ink,95);box(x,y,21,23,milk);box(x+2,y+2,17,16,x==2 and blue or honey)
  if x==2 then
    for _,v in ipairs({{6,11,bark,red},{15,10,ink,sea},{11,14,shadow,gold}}) do
      local j,k,c,f=table.unpack(v)
      oval(x+j,y+k-3,6,7,c);box(x+j-2,y+k-4,4,4,butter)
      bevel(x+j-3,y+k,7,18-k,f)
    end
  else
    box(x+2,y+12,17,6,sea);line(x+5,y+10,x+15,y+6,paper,2);line(x+8,y+13,x+15,y+6,linen,2);box(x+7,y+11,4,1,milk)
  end
  box(x+6,y-2,9,5,0xcbab67);box(x+7,y-2,5,1,0xefde9f)
end
sheet("Living / woven entrance with house slippers",128,64,88,50)
for j=5,44,3 do
  box(1,j,86,1,bark,135);box(0,j-1,86,1,linen);box(3,j-1,81,1,milk)
end
bevel(6,5,77,42,ink,117);bevel(5,3,77,42,deep);bevel(6,4,75,40,sea);bevel(8,6,71,36,mint)
box(9,7,69,34,sea);box(11,9,65,30,linen);box(12,10,63,28,spruce)
box(14,12,59,24,blue)
for j=13,34,3 do box(14,j,59,.5,sea) end
for i=13,72,4 do box(i,12,.5,24,mint) end
for i=16,69,8 do
  for _,j in ipairs({7,38})do box(i,j,4,2,sand);box(i+1,j,2,2,milk) end
end
for _,x in ipairs({26,45,64}) do
  for i=0,7 do
    for _,j in ipairs({-1,1}) do
      box(x-i,23+j*(7-i),2,2,linen);box(x+i,23+j*(7-i),2,2,linen)
    end
  end
  box(x-1,22,4,4,milk);box(x,23,2,2,clay)
end
for _,p in ipairs({{61,13},{71,15}}) do
  local x,y=table.unpack(p)
  oval(x+2,y+11,10,18,deep,143)
  bevel(x-4,y,9,18,bark);bevel(x-3,y+1,7,16,honey);bevel(x-2,y+4,5,12,linen)
  bevel(x-4,y,9,9,clay);bevel(x-3,y+1,7,6,red)
  box(x-2,y+1,4,1,coral);box(x-3,y+6,7,1,milk);box(x-1,y+3,2,2,butter)
end
sheet("Living / umbrella bag and brass key",220,64,118,56)
bevel(6,4,106,10,ink,98);bevel(4,2,106,10,shadow);box(5,3,104,7,wood);box(5,3,104,2,honey)
box(9,3,44,.5,butter);box(21,8,27,1,bark);box(69,6,31,.5,oak)
for _,x in ipairs({12,35,58,81,102}) do
  oval(x,7,7,7,bark);oval(x,6,5,5,honey);box(x-1,5,2,1,paper)
end
line(32,16,32,9,shadow,2);line(32,9,36,6,shadow,2);line(36,6,39,9,shadow,2);box(39,9,2,4,shadow)
line(33,13,33,9,butter);line(34,8,36,7,butter)
for i=0,30 do
  local w=math.floor(10-i*.24)
  box(33-w,16+i,w*2,1,deep);box(34-w,16+i,w*2-2,1,spruce)
  box(34-w,16+i,w*.56,1,sea);box(35-w,16+i,1,1,mint)
  box(32,16+i,math.max(1,w*.4),1,blue)
end
box(31,46,3,5,bark);box(32,46,1,3,honey)
box(26,31,14,3,deep);box(27,31,12,2,butter);box(23,15,20,2,sea)
for j=0,1 do
  line(60+j*3,25,79+j*2,8,shadow,2);line(79+j*2,8,92+j*2,25,shadow,2)
  line(60+j*3,25,79+j*2,8,linen);line(79+j*2,8,92+j*2,25,linen)
end
bevel(59,27,38,27,ink,102);bevel(57,24,38,27,bark);bevel(58,25,36,25,sand);box(59,25,32,22,milk)
box(58,25,36,3,red);box(59,25,31,1,coral);box(61,28,1,18,linen);box(88,28,1,18,linen)
box(58,45,36,4,sea);box(59,45,32,2,blue);leafPair(75,41);leafPair(77,37);box(74,31,3,3,red);box(74,31,2,1,honey)
line(58,9,53,17,bark);line(58,9,62,17,bark);oval(57,18,10,8,bark);oval(57,18,8,6,gold);oval(57,18,5,4,bark)
box(52,21,3,10,bark);box(53,21,1,9,honey);box(52,29,5,2,honey);box(52,26,4,1,butter)
sheet("Study / photos calendar and keepsake board",344,64,150,52)
woodFrame(3,2,140,46);box(7,6,132,38,0xaa7145);box(8,7,130,36,0xbd8751)
for i=0,7 do box(10+15*i,8+i%3*8,8,1,0xc6915a);box(16+14*i,29+i%4*3,4,1,oak) end
local function pin(x,y,c)
  oval(x+1,y+1,5,5,bark,122);oval(x,y,4,4,c);box(x-1,y-1,1.5,1.5,paper)
end
box(15,13,33,29,wood);box(13,11,33,29,milk);box(13,11,33,6,clay);box(13,11,33,3,red)
for i=0,6 do
  for j=0,3 do box(16+i*4,20+j*5,2,2,i==6 and red or sand) end
end
for i=0,3 do box(15+i*8,9,2,5,shadow);box(15+i*8,9,1,4,paper) end
line(26,24,30,28,clay);line(26,28,30,24,clay);pin(30,10,sea)
box(53,15,29,23,wood);box(52,13,29,23,milk);box(54,15,25,14,0x7caaa4);box(54,22,25,7,butter)
oval(73,19,5,5,paper);line(54,26,59,20,spruce,3);line(59,20,67,26,spruce,3);box(54,26,25,3,spruce)
box(57,31,15,1,sand);pin(65,13,red)
box(88,13,18,26,butter);box(87,12,18,26,0xffd078);box(90,18,11,1,wood);box(90,21,8,1,wood);box(90,24,10,1,wood)
leafPair(97,34);pin(96,12,sea)
box(109,21,25,18,sand);box(109,20,25,17,milk);line(109,20,121,29,sand);line(133,20,121,29,sand)
oval(121,29,5,5,red);pin(120,20,red)
for _,v in ipairs({{138,9},{136,16},{141,21},{139,28},{144,33},{140,39},{143,45}}) do leafPair(v[1],v[2]) end

sheet("Kitchen / drying rail above sink",0,124,94,54)
bevel(3,4,90,9,ink,94);bevel(1,2,90,9,bark);box(2,3,88,5,wood);box(2,3,88,1.5,honey)
box(5,3,35,.5,butter);box(55,7,27,1,bark)
for _,x in ipairs({14,32,46,61,78}) do
  box(x,6,3,9,shadow);box(x,6,1,8,gold);box(x,13,4,1,honey);box(x+3,11,1,3,wood)
  oval(x+1,6,4,4,wood);box(x,5,2,1,milk)
end
box(13,10,5,18,ink);box(14,11,3,16,wood);box(14,12,1,14,butter)
oval(16,34,24,24,ink,83);oval(15,33,24,24,ink);oval(15,33,22,22,0x97492e)
oval(14.5,32,21,20,0xc1723a);oval(14.5,32,17,17,0x9a4931);oval(15,33,14,14,0xac5835)
box(10,23,9,1,0xffd486);box(5,30,2,6,butter);box(8,26,2,2,butter);box(18,38,2,1,coral)
for _,x in ipairs({32,46}) do
  box(x,11,4,22,shadow);box(x+1,12,2,19,honey)
  if x==32 then
    oval(34,35,10,13,ink);oval(34,35,9,11,0x687478);oval(34,34,7,9,0xa4b0ac);box(32,32,2,3,paper)
  else
    bevel(42,29,11,14,shadow);box(43,29,9,12,oak);box(43,29,2,12,honey);box(46,33,1,6,bark);box(49,33,1,6,bark)
  end
end
for _,x in ipairs({59,63,66}) do
  line(62,12,x,36,olive,2)
  for i=27,43,5 do leafPair(x+(i%2),i) end
end
box(58,17,10,3,red);box(58,17,8,1,coral)
bevel(71,15,17,32,spruce);box(71,15,16,31,blue);box(73,16,5,30,mint);box(77,16,2,30,sea)
box(81,16,4,30,mint);box(82,16,2,30,frost)
for _,j in ipairs({37,40,44}) do box(71,j,16,1,milk) end
box(71,13,17,4,deep);box(72,14,15,2,mint)
local function bowl(x,y,rice)
  oval(x+2,y+3,19,9,0x603322,131)
  bevel(x-5,y+4,11,4,deep)
  oval(x,y+1,17,12,deep);oval(x,y,16,11,0xb7ccbc);oval(x,y-1,16,9,milk)
  oval(x,y-2,18,9,spruce);oval(x,y-2,16,7,milk);oval(x,y-2,14,6,rice and linen or red)
  if rice then
    oval(x,y-4,13,7,paper);box(x-3,y-5,2,1,linen);box(x+1,y-3,2,1,0xe8daaa)
    box(x+2,y-7,2,1,0xfffdec);box(x-5,y-4,3,1,0xfffdec);box(x-4,y+3,8,1,sea)
  else
    box(x-2,y-4,4,3,milk);box(x+2,y-2,3,2,leaf);box(x-4,y-2,2,2,green);box(x+2,y-5,3,2,olive)
  end
end
for phase=1,2 do
  sheet(phase==1 and "Kitchen / tea before dinner" or "Kitchen / two rice bowls and tomatoes with egg",phase==1 and 160 or 256,124,92,50)
  for _,x in ipairs({5,81}) do
    box(x,32,7,18,ink);box(x+1,36,5,13,bark);box(x+1,39,4,9,wood);box(x+1,40,1,8,oak)
  end
  bevel(1,4,90,36,ink);bevel(1,3,90,35,bark);box(2,32,88,4,wood);box(3,33,85,1,honey)
  bevel(0,1,92,34,shadow);bevel(1,1,90,32,oak);box(2,2,88,29,wood)
  for i=2,29,4 do box(2+i%4,i,82-i%9,1,0x9f673b);box(i+4,i+2,19,1,0x84512e) end
  box(1,2,89,1,honey);box(1,3,1,28,oak)
  box(23,1,47,39,bark);box(23,1,46,38,linen);box(23,1,46,31,0xefe0b6)
  for i=24,64,8 do box(i,1,4,31,0xb0c5a2);box(i,32,4,7,0x7b9887) end
  for j=2,26,8 do
    box(23,j,46,3,0xb0c5a2);for i=24,64,8 do box(i,j,4,3,0x789c86) end
  end
  for i=23,67,3 do box(i,39,1.5,2,milk) end
  box(23,32,46,1,sand);box(23,35,46,2,sea)
  oval(48,20,34,15,bark,112);oval(46,17,34,19,deep)
  oval(46,16,32,18,mint);oval(46,16,30,16,milk);oval(46,16,26,13,sea);oval(46,16,24,12,linen)
  if phase==2 then
    for _,v in ipairs({{39,13,coral},{44,18,red},{51,12,gold},{53,18,coral},{38,17,butter},{42,11,red},{46,14,butter},{49,17,gold}}) do
      local x,y,c=table.unpack(v);oval(x+1,y+1,7,6,clay);oval(x,y,7,5,c);box(x-2,y-2,3,1,c==coral and honey or milk)
    end
    box(41,15,4,2,olive);box(49,10,3,2,leaf);box(52,18,3,2,olive)
    bowl(16,15,true);bowl(77,18,true)
    for _,p in ipairs({{6,25,26,27},{65,7,85,5}}) do
      local x,y,u,v=table.unpack(p)
      for j=0,2,2 do line(x,y+j,u,v+j,ink);line(x,y+j,u-7,v+j-1,butter) end
    end
  else
    for _,p in ipairs({{39,14},{49,12},{45,18},{52,17}}) do
      local x,y=table.unpack(p);oval(x,y,10,9,clay);oval(x,y-1,9,8,coral);oval(x-1,y-2,7,6,gold);box(x-3,y-4,2,1,milk)
      line(x,y-5,x+3,y-6,olive,2)
    end
    for _,p in ipairs({{16,16},{77,19}}) do
      local x,y=table.unpack(p);oval(x+1,y+2,17,9,shadow,117);bevel(x-5,y-7,11,12,spruce);box(x-4,y-6,8,9,mint)
      oval(x,y-6,12,7,sea);oval(x,y-6,10,5,milk);oval(x,y-6,8,4,wood);box(x-3,y,6,1,sea)
    end
  end
end
sheet("Study / green banker lamp",352,124,44,52)
bevel(4,27,26,25,ink);box(6,32,22,17,bark);box(7,33,19,14,wood)
for y=35,44,7 do box(7,y,20,1,shadow);box(8,y+1,17,1,oak) end
box(14,39,6,2,shadow);box(15,39,4,1,honey);box(10,48,14,4,shadow)
bevel(2,19,31,14,ink);bevel(3,20,29,11,wood);box(4,20,27,1,oak);box(4,29,27,1,honey)
oval(15,25,17,7,shadow);oval(15,24,15,6,wood);oval(15,23,12,4,honey)
box(13,8,4,16,shadow);box(14,8,2,15,honey);box(14,10,1,10,butter)
line(14,10,20,4,shadow,3);line(15,10,21,4,honey,1);box(21,4,10,3,shadow);box(21,4,9,1,honey)
bevel(18,4,23,12,deep);bevel(19,4,21,9,spruce);box(21,5,17,7,sea);box(22,5,14,3,blue);box(23,5,8,1,frost)
bevel(16,12,27,5,deep);box(17,13,25,2,blue);box(18,15,23,1,butter)
oval(29,17,13,6,0xffbd47);oval(29,17,10,5,0xfff7bd);box(34,16,1,8,gold);box(33,23,3,3,bark);box(33,23,2,2,honey)
sheet("Kitchen / indigo tea towel",400,124,36,40)
bevel(2,1,32,5,bark);box(3,2,30,2,honey)
box(7,1,23,31,deep);box(7,1,22,30,spruce);box(8,2,20,28,blue);box(8,2,6,28,mint);box(17,2,1.5,28,sea);box(23,2,3,28,mint)
box(10,2,2,28,frost);box(7,1,22,2,mint)
for i=23,29,3 do box(8,i,20,1,milk) end
for x=9,28,3 do box(x,30,1,3,linen) end
sheet("Study / open reading book",440,124,40,24)
bevel(3,6,35,17,ink,109);bevel(2,4,35,17,clay);box(3,5,32,14,sand)
for i=0,15 do
  local k=i<5 and 1 or i>=13 and 2 or 0
  box(4+i,2+k,1,15,i<14 and milk or linen);box(33-i,2+k,1,15,i>=13 and linen or paper)
end
for j=6,13,3 do box(7,j,10-j%4,.5,sand);box(21,j,10-j%3,.5,sand) end
box(25,3,2,17,red);box(26,20,2,2,red);box(19,4,1,14,sand)

for phase,key in ipairs({"Day","Sunset","Night"}) do
  sheet("Study glass / "..key,(phase-1)*82,330,82,54)
  local p=({{0x80acb3,0xabd4ca,0xf3e5ae,0x54796b},{0x9a7782,0xe69772,0xffd38b,0x49475d},{0x324363,0x546887,0x7f8e9a,0x273345}})[phase]
  -- Half-pixel brush around the original desk lamp and wood blinds. This layer
  -- lives in the new atlas, never alters the shared 220 x 284 computer desk.
  local function edge(x1,y1,x2,y2,c)
    box((x1-42)*.5,(y1-27)*.5,(x2-x1+1)*.5,(y2-y1+1)*.5,c)
  end
  for _,r in ipairs({{68,28,94,29},{49,37,93,38},{108,37,136,38},{48,44,93,45},
                     {110,44,123,45},{49,49,92,51},{49,60,93,61},{136,60,152,61}}) do
    edge(r[1],r[2],r[3],r[4],p[1])
  end
  for _,x in ipairs({48,106}) do
    edge(x,68,x+47,88,p[1]);edge(x,75,x+47,88,p[2]);edge(x,81,x+47,88,p[3])
    for i=0,3 do
      edge(x+i*12,81+2*(i%3),x+i*12+11,88,p[4])
      edge(x+i*12+4,85,x+i*12+7,86,butter)
    end
    edge(x+2,68,x+3,82,p[2]);edge(x+16,78,x+18,79,milk);edge(x+19,76,x+21,77,milk);edge(x+22,74,x+24,75,milk)
  end
  edge(48,89,65,101,p[4]);edge(51,90,54,93,butter);edge(151,89,153,101,p[4])
  edge(43,117,65,126,p[4]);edge(43,117,65,118,0x778b7e);edge(48,122,52,123,0xf2cf87)
  edge(151,117,160,127,p[4]);edge(151,119,162,127,p[4]);edge(151,122,181,127,p[4])
  edge(154,121,158,123,gold);edge(163,123,172,127,bark);edge(164,123,172,124,oak)
  for row,v in ipairs({{190,190},{190,191},{190,192},{191,193},{191,194},{192,196},{192,197},
    {192,198},{192,199},{192,200},{192,201},{192,201},{191,201},{190,201},{190,202},{190,202},
    {189,201},{188,200},{188,199},{187,198},{186,197},{151,197},{151,196},{151,196},{151,196},
    {176,195},{176,194},{176,193},{178,192},{181,192},{189,192}}) do
    local left=math.max(174,v[1])
    edge(left,101+row,v[2],101+row,row<16 and 0x684629 or 0x8d5733)
  end
  edge(198,101,198,102,shadow);edge(199,103,199,103,bark)
  edge(174,120,175,120,honey);edge(173,121,179,121,honey);edge(173,122,180,123,oak)
  edge(175,124,187,125,honey);edge(181,126,189,127,oak);edge(198,112,200,114,wood)
end
sheet("Lamp / small pool on wall",182,180,74,70)
for _,p in ipairs({{70,64,15},{58,56,21},{46,46,28},{36,36,30},{24,26,46},{16,18,62}}) do oval(37,35,p[1],p[2],0xffcb60,p[3]) end
sheet("Floor / patch of window light",260,182,234,159)
for i=0,146 do
  local x=math.floor(6+i*.51)
  local w=math.floor(34+i*.04)
  local a=({44,57,38})[i<42 and 1 or i<101 and 2 or 3]
  if i>142 then a=16 end
  for j=0,3 do
    local left=x+j*(w+3)
    if not(i>=42 and i<47 or i>=101 and i<106) then
      box(left,i+5,w,1,0xffdf8a,a)
      box(left-1,i+5,1,1,0xffdf8a,19)
    end
  end
end
sheet("Floor / lamp spill",0,250,152,80)
for _,p in ipairs({{150,76,14},{124,66,21},{98,56,28},{80,46,34},{58,34,38}}) do oval(76,40,p[1],p[2],0xffc658,p[3]) end
finish()
atlas:saveAs(dest.."/home_keepsakes.aseprite")
canvas:saveAs(dest.."/HomeKeepsakes.png")
