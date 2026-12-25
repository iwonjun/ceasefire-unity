local sel=game:GetService("Selection")
local src=sel:Get()[1]
assert(src and src:IsA("Model"),"Select Training_Modules")
assert(not workspace:FindFirstChild("Training_Camp07"),"Training_Camp07 already exists")
local meta={@META@}
local rows={@ROWS@}
local library={}
for _,p in src:GetDescendants() do
 if p:IsA("MeshPart") then library[p.Name]=p end
end
for _,r in meta do
 local p=assert(library[r[1]],r[1])
 assert((p.Size-Vector3.new(r[2],r[3],r[4])).Magnitude<.08,"Check scale "..r[1].." "..tostring(p.Size))
end
local model=Instance.new("Model")
local list={}
for j,row in rows do
 local r=meta[row[1]]
 local p=library[r[1]]:Clone()
 p.CFrame=CFrame.new(row[2],row[3],row[4])*CFrame.Angles(0,math.rad(row[5]),0)*CFrame.new(r[5],r[6],r[7])
 p.Name="P_"..j.."_"..r[1]
 p.Parent=model
 table.insert(list,p)
end
assert(#list==@COUNT@)
local boxes={@COL@}
local folder=Instance.new("Folder")
folder.Name="TRN_Collision"
for _,r in boxes do
 local p=Instance.new("Part")
 p.Name=r[1]
 p.Size=Vector3.new(r[5],r[6],r[7])
 p.CFrame=CFrame.new(r[2],r[3],r[4])
 p.Anchored=true
 p.Transparency=1
 p.CastShadow=false
 p.CanCollide=true
 p.CanTouch=false
 p.CanQuery=true
 p.Parent=folder
end
for _,v in list do
 v.Anchored=true
 v.CanCollide=false
 v.CanTouch=false
 v.CanQuery=false
 if v.Name:match("_Neon$") then v.Material=Enum.Material.Neon
 elseif v.Name:match("_Glass$") then v.Material=Enum.Material.Glass v.Transparency=.24 end
end
folder.Parent=model
model.Name="Training_Camp07"
model:SetAttribute("TRN_MeshCount",#list)
model:SetAttribute("TRN_CollisionCount",#boxes)
print("CAMP07",#list,#boxes)
model.WorldPivot=CFrame.identity
model.Parent=workspace
if src:IsDescendantOf(workspace) then src.Parent=game:GetService("ServerStorage") end
sel:Set({model})
workspace.CurrentCamera.CFrame=CFrame.lookAt(Vector3.new(4.5,15,21),Vector3.new(0,10,-130))



