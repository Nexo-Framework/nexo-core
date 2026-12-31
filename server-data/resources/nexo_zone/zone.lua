-- Conti usati sia dal gioco sia dal server. | EN: maths shared by client and server.
for _, z in ipairs(Config.Zone) do
    local a = math.rad(z.gradi or 0.0)
    z.cos, z.sin = math.cos(a), math.sin(a)
end

--- La zona che contiene il punto, o nil.
function ZonaDi(p)
    for _, z in ipairs(Config.Zone) do
        if p.z >= z.basso and p.z <= z.alto then
            local dx, dy = p.x - z.x, p.y - z.y
            if math.abs(dx * z.cos + dy * z.sin) <= z.lungo / 2 and math.abs(dy * z.cos - dx * z.sin) <= z.largo / 2 then return z end
        end
    end
end
