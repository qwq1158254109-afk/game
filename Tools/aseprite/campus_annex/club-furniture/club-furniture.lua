-- Campus club furniture pilot. Native drawing grid = one cell per 2 exported pixels.
-- Both orientations use the same muted frame/webbing palette, but different artwork.
local rgba=app.pixelColor.rgba
local out=app.params.output
local function rgb(v) return rgba(v>>16,(v>>8)&255,v&255,255) end
local function draw(img,x,y,w,h,c)
  local p=rgb(c)
  for j=y,y+h-1 do for i=x,x+w-1 do img:drawPixel(i,j,p) end end
end
local function line(img,x,y,u,v,c)
  local n=math.max(math.abs(u-x),math.abs(v-y),1)
  for i=0,n do img:drawPixel(math.floor(x+(u-x)*i/n+.5),math.floor(y+(v-y)*i/n+.5),rgb(c)) end
end
local function make(w,h)
  return Image(w,h,ColorMode.RGB)
end
local function export(name,w,h,layers)
  local flat=Sprite(w,h,ColorMode.RGB)
  local native=Sprite(layers[1][2].width,layers[1][2].height,ColorMode.RGB)
  for i,v in ipairs(layers) do
    local label,img=v[1],v[2]
    local src=i==1 and native.layers[1] or native:newLayer();src.name=label
    if i==1 then src:cel(1).image=img else native:newCel(src,1,img,Point(0,0)) end
    local dst=i==1 and flat.layers[1] or flat:newLayer();dst.name=label
    local layer=make(w,h)
    for y=0,h-1 do
      for x=0,w-1 do
        layer:drawPixel(x,y,img:getPixel(x//2,y//2))
      end
    end
    if i==1 then dst:cel(1).image=layer else flat:newCel(dst,1,layer,Point(0,0)) end
  end
  native:saveAs(app.fs.joinPath(out,name..".aseprite"))
  flat:saveCopyAs(app.fs.joinPath(out,name..".png"))
  flat:close();native:close()
end

local function tableLayers()
  local w,h=246,121
  local a,b,c=make(w,h),make(w,h),make(w,h)
  local border,shadow,apron,light=0x64432f,0x784e34,0x956642,0xc49a69
  -- Legs sit at the same contact row and cover the same footprint.
  for _,x in ipairs{9,226} do
    draw(a,x,83,10,34,border);draw(a,x+1,84,7,32,apron)
    draw(a,x+1,88,2,21,x<30 and 0xc29260 or 0xa77a51)
    draw(a,x+7,88,1,27,shadow)
    draw(a,x+1,112,7,3,0x805c42)
    draw(a,x,116,10,2,0x5e422f)
  end
  draw(a,11,81,224,13,border); draw(a,13,82,220,10,shadow)
  draw(a,13,88,220,3,apron);draw(a,13,91,220,1,0xa87b52)
  draw(a,3,78,240,9,border);draw(a,4,79,238,6,apron)
  draw(a,4,79,238,1,light);draw(a,5,84,236,1,0x815738)
  -- Consistent shallow top-down projection. Thickest edge is the front fascia.
  local fills={0xbc925f,0xb68a58,0xbd9160,0xb38956,0xbb8d5d}
  local starts={4,17,33,51,64}
  for y=3,79 do
    local left=13-math.floor((y-3)*10/76+0.5)
    local right=245-left
    draw(b,left,y,right-left+1,1,border)
    if y>=4 and y<78 then
      local index=1
      for j=1,#starts do if y>=starts[j] then index=j end end
      draw(b,left+1,y,right-left-1,1,fills[index])
      draw(b,left+1,y,1,1,0xd1a571)
      draw(b,right-1,y,1,1,0x9d704d)
      if y==starts[index] then
        draw(b,left+1,y,right-left-1,1,index==1 and 0xd7ac77 or 0xa5794f)
      elseif y==starts[index]+1 then
        draw(b,left+1,y,right-left-1,1,0xc99b66)
      end
    end
  end
  draw(b,5,77,236,1,0xd1a06e);draw(b,4,78,238,1,0xb88355)
  -- Small plank joints and sparse hand-placed grain; no noisy photographic grain.
  for _,p in ipairs{{84,6,15},{177,7,15},{56,18,32},{137,19,31},{203,19,31},
    {101,34,50},{184,34,49},{58,52,63},{151,52,63},{105,65,76},{193,65,76}} do
    line(b,p[1],p[2],p[1]-(p[2]%3)*2,p[3],0xa67b50)
  end
  for _,p in ipairs{{33,13,20},{108,8,29},{147,12,18},{188,14,20},{210,25,15},{68,27,17},
    {32,41,29},{113,43,17},{135,45,27},{184,40,24},{72,57,23},{100,54,20},{191,58,25},
    {28,69,33},{123,72,13},{155,67,24},{212,70,18}} do
    draw(b,p[1],p[2],p[3],1,(p[2]%4==0) and 0xc89a66 or 0xac8054)
    draw(b,p[1]+4,p[2]+2,math.max(3,p[3]//3),1,0xc69664)
  end
  -- One tucked club leaflet, not a bright interactive marker.
  draw(c,32,22,19,10,0x8f6846); draw(c,30,20,20,10,0xc1ac85)
  draw(c,31,20,17,8,0xe2cb9d); draw(c,32,21,13,1,0xc2ab7d)
  draw(c,34,23,9,1,0xb09b73);draw(c,34,25,10,1,0xb9a075)
  draw(c,44,20,4,3,0xb16449);draw(c,45,20,2,1,0xd49167)
  return {{'01  Solid legs and apron',a},{'02  Warm ash top and board joints',b},{'03  Club leaflet',c}}
end

local function chairLayers(rear)
  local a,b=make(47,75),make(47,75)
  local rim,iron,light,shadow=0x54483a,0x746957,0xaa9b7c,0x625747
  -- Legs finish on the existing contact row. Rear has far feet behind the frame.
  for _,x in ipairs{3,35} do
    draw(a,x,17,5,51,rim)
    draw(a,x+1,18,3,47,iron)
    draw(a,x+1,19,1,46,x==3 and light or 0x897c65)
    draw(a,x+1,66,3,3,0x534a3c)
  end
  draw(a,8,6,27,2,rim);draw(a,6,8,31,3,rim)
  draw(a,8,7,26,1,light);draw(a,9,8,25,1,iron)
  draw(a,5,10,5,6,shadow);draw(a,34,10,5,6,shadow)
  draw(a,6,11,2,4,light);draw(a,35,11,2,4,iron)
  if rear then
    for _,x in ipairs{11,29} do
      draw(a,x,42,4,13,0x635b48);draw(a,x+1,43,1,10,0x8e8269)
    end
    draw(a,7,43,29,3,rim);draw(a,9,43,24,1,0xa09072)
    draw(a,7,49,30,2,rim);draw(a,8,49,28,1,iron)
  else
    draw(a,7,47,29,4,rim);draw(a,8,47,26,1,0x928470)
  end
  local dark,fill,upper,edge=0x42483a,0x737d60,0x879170,0x596348
  draw(b,10,10,24,27,dark);draw(b,8,13,28,21,dark)
  draw(b,10,13,24,21,fill);draw(b,11,12,22,3,upper)
  draw(b,10,15,2,16,upper);draw(b,32,16,2,16,edge)
  if rear then
    draw(b,11,28,22,3,0x6a7558);draw(b,8,33,28,3,edge)
    draw(b,10,32,25,1,0xa69b7e);draw(b,9,34,26,1,0x79715d)
    draw(b,10,32,2,1,0x4f5141);draw(b,32,32,2,1,0x4f5141)
  else
    draw(b,9,34,26,3,edge);draw(b,8,37,29,10,dark)
    draw(b,9,38,27,6,fill);draw(b,10,38,24,2,upper)
    draw(b,10,43,24,2,edge);draw(b,10,45,25,1,0x687151)
  end
  return {{'01  Calm warm-grey steel frame',a},{rear and '02  Rear shell and fasteners' or '02  Upper shell and seat cushion',b}}
end
export("CampusClubTable",491,241,tableLayers())
export("CampusClubChair-Front",93,150,chairLayers(false))
export("CampusClubChair-Rear",93,150,chairLayers(true))
