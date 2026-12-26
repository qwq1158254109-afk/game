-- Upper-left window light; soft, stepped cast on boards, dark tight contact against each foot.
-- Use a single shared transparent plane: it sits over the rugs, below the actors and props.
return function(spec,shade,props,px,py,load)
  local pc=app.pixelColor
  local function shadow(x,y,w,h,power,soft)
    for j=-h,h,2 do
      local edge=soft and math.sqrt(1-(j/h)^2) or math.min(1,.84+(h-math.abs(j))*.05)
      local dx=math.floor(w*edge)
      for yy=y+j,y+j+1 do
        for xx=x-dx,x+dx do
          if xx>=160 and yy>=160 and xx<shade.width-160 and yy<shade.height-160 then
            local a=pc.rgbaA(shade:getPixel(xx,yy))
            if power>a then shade:drawPixel(xx,yy,pc.rgba(49,22,20,power)) end
          end
        end
      end
    end
  end
  for _,f in ipairs(spec.furniture) do
    if f[5]~="none" then
      local img=load(props..f[2]..".png")
      local x,y=px(f[3]),py(f[4])
      local soft=f[2]:find("cushion") or f[2]:find("plant") or f[2]:find("chair")
      local h=math.floor(math.min(img.height*.13,18))
      local w=math.floor(img.width*(soft and .425 or .47))
      local drift=math.floor(math.min(img.height*.09,19))
      shadow(x+drift,y-h+6,w+8,h+10,25,soft)
      shadow(x+drift,y-h+4,w+4,h+6,44,soft)
      shadow(x+3,y-h+2,w,h+4,58,soft)
      if soft then shadow(x,y-4,math.floor(w*.84),8,91,true)
      else
        shadow(x,y-4,w-3,6,82,false)
        for _,d in ipairs({-1,1}) do shadow(x+d*(w-8),y-1,10,4,107,true) end
      end
    end
  end
  -- One soft cast and two very tight soles. Do not put the cast in the
  -- character PNG: that would expand its 64px bounds and change the pivot.
  for _,actor in ipairs(spec.npcs or {}) do
    if actor[1]=="FamilyNpcObject" then
      local x,y=px(actor[4]),py(actor[5])
      shadow(x+9,y-4,38,11,30,true)
      shadow(x+4,y-3,30,8,54,true)
      for _,dx in ipairs({-11,11}) do
        shadow(x+dx,y-2,12,6,80,true)
        shadow(x+dx,y-2,8,4,113,true)
      end
    end
  end
end
