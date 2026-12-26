-- Living-room variant: project the approved door pixels onto the west wall.
-- East mirrors the planar projection in Unity so both thresholds face the room.
local root=assert(app.params["root"]):gsub("\\","/")
local out=(app.params["out"] or root):gsub("\\","/")
local props="/Assets/Art/Pixel/Generated/HomeReference/Props/"
local function project(src, east)
  assert(src.width==160 and src.height==160)
  local img=Image(160,160,ColorMode.RGB)
  for y=0,159 do
    for x=0,159 do
      img:drawPixel(east and 159-x or x,y,src:getPixel(y,x))
    end
  end
  return img
end
local first
local source=Sprite(160,160,ColorMode.RGB)
source.layers[1].name="Oak and four-pane glass / west projection"
for i=0,3 do
  local suffix=i==0 and "" or "_open_0"..i
  local panel=Image{fromFile=root..props.."home_ref_door_inwall"..suffix..".png"}
  first=first or panel
  local frame=project(panel,false)
  frame:saveAs(out..props.."home_ref_living_door_side"..suffix..".png")
  if i==0 then source.cels[1].image=frame else
    source:newCel(source.layers[1],source:newEmptyFrame(),frame,Point(0,0))
  end
  source.frames[i+1].duration=1/12
end
source:saveAs(out.."/Tools/aseprite/living_side_door.aseprite")
local layout=app.open(root.."/Tools/aseprite/living_layout.aseprite")
local count=0
for _,layer in ipairs(layout.layers) do
  if layer.name=="Door_West_Preview" or layer.name=="Door_East_Preview" then
    local cel=assert(layer:cel(1))
    cel.image=project(first,layer.name=="Door_East_Preview")
    count=count+1
  end
end
assert(count==2)
layout:saveAs(out.."/Tools/aseprite/living_layout.aseprite")
print("PASS four west frames and both preview layers")

