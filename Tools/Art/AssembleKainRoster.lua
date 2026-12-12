-- Re-ink a fighter's own full-size combat atlas and anchor each cell at the feet.
-- Run through build_kain_roster.py so the input is the original class animation.
local name = app.params.name
local styles = {
  Orin   = {scale=.83, paper=139, accent={145,73,186}},
  Ruan   = {scale=.81, paper=160, accent={189,43,41}},
  Vesper = {scale=.84, paper=157, accent={38,154,124}}
}
local style = assert(styles[name])
local pc = app.pixelColor
local function pigment(r,g,b)
  if name == "Orin" then return b > g*1.1 and r > g*1.16 and b > 35 end
  if name == "Vesper" then return g > r*1.09 and g >= b and g > 32 end
  return r > 50 and r > g*2.1 and b >= g*.60 and r > b*1.7
end

local source = Image{fromFile=app.params.source}
local sprite = assert(app.open("Assets/Art/"..name.."/Sprite_"..name..".aseprite"))
local size = sprite.width
local cols = source.width // size
local scaled = math.floor(size*style.scale+.5)
local left = math.floor((size-scaled)*.5+.5)
local top = math.floor((size-scaled)*.9+.5)
local sheet = Image(source.width,source.height,ColorMode.RGB)
local function luma(p)
  return .30*pc.rgbaR(p)+.59*pc.rgbaG(p)+.11*pc.rgbaB(p)
end
local offsets = {{0,-2},{0,2},{-2,0},{2,0}}
for i,frame in ipairs(sprite.frames) do
  local x0,y0=(i-1)%cols*size,((i-1)//cols)*size
  local cell=Image(size,size,ColorMode.RGB)
  for y=1,size-2 do
    for x=1,size-2 do
      local px=source:getPixel(x0+x,y0+y)
      local a=pc.rgbaA(px)
      if a>20 then
        local r,g,b=pc.rgbaR(px),pc.rgbaG(px),pc.rgbaB(px)
        local value=luma(px)
        local sum,count=value*2,2
        for _,d in ipairs(offsets) do
          local xx,yy=x+d[1],y+d[2]
          if xx>=0 and xx<size and yy>=0 and yy<size then
            local neighbor=source:getPixel(x0+xx,y0+yy)
            if pc.rgbaA(neighbor)>96 then sum=sum+luma(neighbor);count=count+1 end
          end
        end
        local mass=sum/count
        if pigment(r,g,b) then
          local k=value>50 and 1 or .65
          r,g,b=math.floor(style.accent[1]*k),math.floor(style.accent[2]*k),math.floor(style.accent[3]*k)
        elseif mass>style.paper and value>style.paper*.82 then
          r,g,b=225,200,161
        elseif mass>style.paper*.70 and value>mass+19 then
          r,g,b=145,120,92
        elseif mass>style.paper*.5 and value>style.paper*.48 then
          r,g,b=53,44,37
        else
          r,g,b=18,16,14
        end
        cell:drawPixel(x,y,pc.rgba(r,g,b,a))
      end
    end
  end
  -- Nearest-neighbour scaling retains ink edge contrast at battle-camera size.
  cell:resize(scaled,scaled)
  local tile=Image(size,size,ColorMode.RGB)
  tile:drawImage(cell,Point(left,top))
  tile:saveAs(string.format("Tools/Roster/Frames/%s/%02d.png",name,i-1))
  sheet:drawImage(tile,Point(x0,y0))
  local layer=sprite.layers[1]
  local old=layer:cel(frame)
  if old then sprite:deleteCel(old) end
  sprite:newCel(layer,frame,tile,Point(0,0))
end
sprite:saveAs(sprite.filename)
sheet:saveAs("Assets/Resources/"..name.."/Sprite_"..name..".png")
