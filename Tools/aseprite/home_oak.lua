-- Hand-authored 64 PPU furnishing variants. Compile with Aseprite -b --script-param root=... --script Tools/aseprite/home_oak.lua.
-- Original reference sprites stay intact. Both meal states use one silhouette, same feet and occlusion.
local dir=assert(app.params.root):gsub("\\","/") .. "/Assets/Art/Pixel/Generated/HomeReference/Props/"
local pc=app.pixelColor
local img
local function tone(hex,d)
  return pc.rgba(((hex>>16)&255)+d,((hex>>8)&255)+d,(hex&255)+d,255)
end
local function dot(x,y,c,d)
  if x>=0 and y>=0 and x<img.width and y<img.height then img:drawPixel(x,y,tone(c,d or 0)) end
end
local function rect(x,y,w,h,c)
  for j=y,y+h-1 do for i=x,x+w-1 do dot(i,j,c) end end
end
local function oval(x,y,a,b,c)
  for j=-b,b do
    local dx=math.floor(a*math.sqrt(1-(j/b)^2))
    rect(x-dx,y+j,2*dx+1,1,c)
  end
end
-- Reuse the house's actual walnut, mouldings, hardware and cast shadows.
-- These are the existing matched-set sources, never a rescaled preview image.
local function reference(name)
  local path=dir.."home_ref_"..name..".png"
  return assert(Image{fromFile=path},path)
end
local function patch(source,sx,sy,w,h,x,y)
  for j=0,h-1 do for i=0,w-1 do
    local p=source:getPixel(sx+i,sy+j)
    if pc.rgbaA(p)>0 then img:drawPixel(x+i,y+j,p) end
  end end
end
local function save(name)
  img:saveAs(dir.."home_oak_"..name..".png")
end
local function drawerUnit()
  -- Native cabinet legs and brass handles; swap the paper stack for a book and mug.
  img=Image(reference("small_cabinet"))
  local desk=reference("coffee_table")
  patch(desk,0,1,80,51,0,0)
  -- The original top continues to the right; close it with the cabinet's own edge.
  patch(reference("small_cabinet"),75,0,5,53,75,0)
  save("drawers")
end
local function bookcase()
  img=Image(reference("tall_bookshelf"))
  -- A second copy should not repeat the same plant, frame and book sequence.
  -- Use the storage boxes from the wardrobe; keep both vertical posts in place.
  local trim=reference("wardrobe")
  for y=0,65 do for x=0,118 do
    local u=x<13 and x or x+119
    if x<13 and y<29 then img:drawPixel(x,y,0)
    else img:drawPixel(x,y,trim:getPixel(u,y)) end
  end end
  -- Cut back the isolated left sliver of the basket and box.
  for y=0,58 do for x=3,30 do
    if y<28 then img:drawPixel(x,y,0)
    else img:drawPixel(x,y,trim:getPixel(217+(x-3)%14,y)) end
  end end
  local books=reference("tall_bookshelf")
  for _,band in ipairs({{80,105},{150,180},{191,225}}) do
    for y=band[1],band[2] do for x=12,106 do
      img:drawPixel(x,y,books:getPixel(118-x,y))
    end end
  end
  save("library")
end
local function tableBody()
  img=Image(184,100,ColorMode.RGB)
  -- Reuse the exact coffee-table legs and the rim. Fill the clear tabletop
  -- from the bare strip of island so both dinner states share a silhouette.
  local table=reference("coffee_table")
  patch(table,0,0,table.width,table.height,0,0)
  local island=reference("kitchen_island")
  for y=4,66 do for x=4,178 do
    local u=(x+13)%116
    if u>57 then u=115-u end
    local v=(y+7)%72
    if v>35 then v=71-v end
    local c=island:getPixel(75+u,25+v)
    local l=math.floor(4-6*x/178-3*y/66)
    img:drawPixel(x,y,pc.rgba(pc.rgbaR(c)+l,pc.rgbaG(c)+l,pc.rgbaB(c)+l,255))
  end end
end
local function cup(x,y)
  oval(x+2,y+4,13,7,0x603219);oval(x+1,y+2,11,6,0xd6a972);oval(x,y+1,11,5,0xeac69d)
  oval(x+7,y-4,4,4,0x7b4025);oval(x+7,y-4,3,3,0xe7c588);oval(x+7,y-4,2,1,0x925125)
  oval(x,y-2,6,5,0xb68a54);rect(x-6,y-8,12,7,0xe7ce9b)
  rect(x-4,y-6,2,5,0xffeabe);oval(x,y-8,6,4,0xffe6b1);oval(x,y-8,5,3,0xa25623)
  oval(x-1,y-8,3,2,0x683622);rect(x-3,y-9,2,1,0xe7bb6b)
end
local function runner()
  for j=1,78 do for i=58,124 do
    local d=((i//9+j//9)%2==0) and 5 or -4
    local k=(i%9<3 and 1 or 0)+(j%9<3 and 1 or 0)
    local c=({0xddb780,0xbe824d,0x9a5d37})[k+1]
    if i<62 or i>120 or (j>70 and j<74) then c=0x984730 end
    if j>64 then d=d-24 end
    dot(i,j,c,d)
  end end
  rect(58,78,67,2,0x673617)
  for i=58,124,4 do rect(i,79,2,3+(i%3),0xd99e67) end
end
local function plate(x,y)
  oval(x+2,y+5,21,13,0x623314);oval(x,y+2,20,13,0x6a4224);oval(x,y,20,13,0xe8c18d)
  oval(x-1,y-1,19,12,0xeed5a5);oval(x,y,17,10,0x9eaa94);oval(x,y,16,9,0xe8c594)
  oval(x,y+1,12,7,0xe3bd8a)
  rect(x-14,y+17,30,2,0x572714);rect(x-14,y+20,30,2,0x54200d)
  rect(x-13,y+17,10,1,0xe9a651);rect(x-13,y+20,10,1,0xe9a651)
end
local function meal(evening)
  tableBody();runner()
  if evening then
    plate(31,33);plate(152,33);plate(92,32)
    for i=0,6 do
      local cx,cy=84+(i*9)%17,27+(i*7)%10
      oval(cx,cy+2,6,4,0x98502e);oval(cx,cy,6,4,i%2==0 and 0xc96634 or 0x72833b)
      rect(cx-4,cy-2,4,2,0xf7be55)
    end
    cup(49,14);cup(133,13)
  else
    oval(95,41,24,11,0x824528);oval(92,37,22,12,0x5b2b13)
    oval(92,35,21,12,0xad7035);oval(92,34,18,10,0x784117)
    for i=0,4 do
      local x,y=79+(i*7)%26,25+(i*9)%13
      oval(x+1,y+1,8,7,0x703119);oval(x,y,7,7,i%2==0 and 0xe9983c or 0xbf4a28)
      oval(x-3,y-2,3,2,0xf4c475);rect(x,y-8,2,3,0x4f4419);oval(x+3,y-8,3,2,0x738137)
    end
    cup(34,35);cup(143,20)
  end
  save(evening and "supper" or "table")
end
drawerUnit();bookcase();meal(false);meal(true)
