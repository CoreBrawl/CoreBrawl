-- Replace every frame of a roster .aseprite file with the Kain-body frames built by
-- Tools/Art/build_kain_roster.py, keeping the file's tags, frame durations and layer.
-- aseprite -b --script-param file=Assets/Art/Ruan/Sprite_Ruan.aseprite
--             --script-param frames=Tools/Roster/Frames/Ruan --script Tools/Art/AssembleKainRoster.lua
local sprite = assert(app.open(app.params.file))
local dir = app.params.frames
local layer = sprite.layers[1]
for i, frame in ipairs(sprite.frames) do
  local path = string.format("%s/%02d.png", dir, i - 1)
  local image = Image{ fromFile = path }
  assert(image and image.width == sprite.width and image.height == sprite.height, path)
  local cel = layer:cel(frame)
  if cel then sprite:deleteCel(cel) end
  sprite:newCel(layer, frame, image, Point(0, 0))
end
sprite:saveAs(app.params.file)
