
-- Club colour, form and foot-contact paint. Drawn in the native 32px/world grid.
local out,source=app.params.output,app.params.source
local fs,p=app.fs,app.pixelColor
local function rgb(v,a) return p.rgba(v>>16,(v>>8)&255,v&255,a or 255) end
local function open(name) local s=app.open(fs.joinPath(source,name)); assert(s,name); return s end
local function render(s,name,w,h)
  local temp=fs.joinPath(out,name.."-grid.png")
  s:saveAs(fs.joinPath(out,name..".aseprite"));s:saveCopyAs(temp)
  local flat=Image{fromFile=temp}
  if not w then return end
  local spr=Sprite(w,h,ColorMode.RGB)
  local doubled=Image(w,h,ColorMode.RGB)
  for y=0,h-1 do for x=0,w-1 do doubled:drawPixel(x,y,flat:getPixel(x//2,y//2)) end end
  spr.layers[1]:cel(1).image=doubled
  spr:saveCopyAs(fs.joinPath(out,name..".png"));spr:close()
end
local function add(s,label)
  local a=s:newLayer();a.name=label
  local c=s:newCel(a,1,Image(s.width,s.height,ColorMode.RGB),Point(0,0))
  return c.image
end
local function shadowBox(i,x,y,w,h,a)
  local n=rgb(0x483535,a)
  for v=y,y+h-1 do for u=x,x+w-1 do
    if u>=0 and v>=0 and u<i.width and v<i.height and p.rgbaA(i:getPixel(u,v))<a then i:drawPixel(u,v,n) end
  end end
end
local function shadowPolygon(i,points,a)
  for y=0,i.height-1 do
    local xs={}
    for n=1,#points,2 do
      local m=n+2<=#points and n+2 or 1
      local x0,y0,x1,y1=points[n],points[n+1],points[m],points[m+1]
      if (y0<=y and y<y1) or (y1<=y and y<y0) then xs[#xs+1]=x0+(y-y0)*(x1-x0)/(y1-y0) end
    end
    table.sort(xs)
    for n=1,#xs,2 do
      local l,r=math.ceil(xs[n]),math.floor(xs[n+1] or xs[n])
      shadowBox(i,l,y,r-l+1,1,a)
    end
  end
end
local function foot(i,x,y,w,d)
  -- Each group starts under the physical foot instead of a centered drop shadow.
  shadowPolygon(i,{x-w,y-d,x+w,y-d,x+w+8,y+d,x-w+4,y+d},45)
  shadowBox(i,x-w+2,y-d+1,w*2-1,d,69)
end
local function tint(f,w,h,m,post)
  local s=open(f..".aseprite")
  for _,l in ipairs(s.layers) do
    local c=l:cel(1)
    if c then
      local i=Image(c.image)
      for y=0,i.height-1 do for x=0,i.width-1 do
        local q=i:getPixel(x,y)
        local v=(p.rgbaR(q)<<16)|(p.rgbaG(q)<<8)|p.rgbaB(q)
        if p.rgbaA(q)>0 and m[v] then i:drawPixel(x,y,rgb(m[v],p.rgbaA(q))) end
      end end
      c.image=i
    end
  end
  if post then post(s) end
  render(s,fs.fileName(f),w,h);s:close()
end
local chair={
  [0x737d60]=0x798f65, [0x879170]=0x9ba980, [0x596348]=0x596d4d,
  [0x44483b]=0x4a5b43,[0x42483a]=0x4b5543,[0x6a7558]=0x718260,
  [0x687151]=0x647957,[0xaa9b7c]=0xb4a38a,[0x54483a]=0x514436
}
tint("CampusClubChair-Front",93,150,chair)
tint("CampusClubChair-Rear",93,150,chair)
tint("CampusClubTable",491,241,{
  [0xbc925f]=0xbf9460,[0xb68a58]=0xb88a56,[0xbd9160]=0xc39863,[0xb38956]=0xb98d5a,
  [0xbb8d5d]=0xbe8f5e,[0x956642]=0x8a5b3c,[0x784e34]=0x714631,
  [0xd7ac77]=0xe0b180,[0xc99b66]=0xd1a169,[0xc49a69]=0xd0a16e
})
tint("facilities/ClubFinal_Sofa",265,184,{
  [0x7c8067]=0x7c916a,[0x959781]=0x9eaa83,[0x6f745b]=0x6d805e,
  [0x565b48]=0x515e46,[0x92967b]=0x8d9d75,[0x626750]=0x606c52,
  [0x90947b]=0x9cab85,[0x878c6e]=0x90a27a,[0xae8055]=0xb8895a,[0x986740]=0x956441
})
tint("facilities/ClubFinal_CoffeeTable",161,134,{
  [0xae8055]=0xb4895f,[0xd2a36f]=0xe1b782,[0x986740]=0x936142,[0x78523a]=0x79523a
})
tint("facilities/ClubFinal_GreenRug",344,172,{
  [0x565b48]=0x626f6e,[0x8f8a6d]=0x8b9490,[0x9b9477]=0x9ca29a,[0x817e63]=0x738381,
  [0x989171]=0x8e9d96,[0xa9a284]=0xbfb19d,[0x9d8c70]=0xab8d77,[0x9d977b]=0x97a19b
},function(s)
  local i=add(s,"03  Coffee table contact on rug")
  shadowPolygon(i,{49,48,115,48,127,61,60,65},32)
  foot(i,53,56,5,3);foot(i,120,56,5,3)
end)
tint("facilities/ClubFinal_LowCabinet",228,158,{
  [0xae8055]=0xb78a59,[0xb78c60]=0xc39565,[0xd2a36f]=0xd9af79,
  [0x986740]=0x9d6843,[0x78523a]=0x785036,[0xe1b679]=0xe2b474
})
tint("facilities/ClubFinal_StandingFan",112,175,{
 [0x77796c]=0x778985,[0xaaa898]=0xb1b4a0,[0x585c54]=0x566f6a,
 [0x7e9694]=0x74968f,[0x85887b]=0x869b92,[0x9a9c8b]=0x95aaa0,[0x5d6259]=0x637872
})
tint("facilities/ClubFinal_TallPlant",102,203,{
  [0x7d8567]=0x849866,[0x71795c]=0x70875c,[0x565b48]=0x4c6045,[0x959781]=0x9ba97a,
  [0x986740]=0xa16c4e,[0x78523a]=0x784d3e
})
tint("facilities/ClubFinal_NoticeBoard",274,191,{
  [0xae8961]=0xae8558,[0xb79871]=0xbe986c,[0xb47159]=0xba775a,[0x977753]=0x987753
})

local s=open("../ClubRoom.aseprite")
local g=add(s,"06  Window-direction contact and cast shadows")
-- Grid anchor: (384+32*x,256-32*y). Paint floor, not the furniture sprite order.
-- Long table, six chair pairs, couch, storage and lightweight props.
shadowPolygon(g,{231,326,470,326,485,338,467,355,245,349},32)
foot(g,235,340,6,4);foot(g,460,340,6,4)
for _,y in ipairs{266,378} do
  for _,x in ipairs{283,350,418} do
    shadowPolygon(g,{x-17,y-7,x+14,y-7,x+24,y+5,x-3,y+6},23)
    foot(g,x-15,y,3,2);foot(g,x+13,y,3,2)
  end
end
shadowPolygon(g,{560,327,672,327,690,338,681,347,570,343},35)
foot(g,566,335,5,3);foot(g,670,335,5,3)
shadowPolygon(g,{66,201,141,201,153,211,145,218,73,215},33)
shadowPolygon(g,{153,193,256,193,272,203,260,208,164,205},35)
foot(g,282,191,10,4);foot(g,602,183,10,4)
shadowPolygon(g,{616,244,644,244,663,256,638,256},27)
foot(g,636,247,8,4)
-- The coat stand touches the dark doorway: avoid painting a second floor shadow on the jamb.
render(s,"ClubRoom",1536,1024);s:close()
