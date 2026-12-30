"""Tonatitlan's plan, painted by Muse (29 Dec), made ready for the game: python3 Tools/art/map_city.py <folder with city_painting.png>
It covers TonatitlanPlan's edges exactly (CampaignCityMap.cs); a .bytes file, so Unity leaves it alone, read by CityTexture."""
import os, sys
from PIL import Image
im = Image.open(os.path.join(sys.argv[1], "city_painting.png")).convert("RGB"); assert im.size == (2560, 2020), im.size
out = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Assets/Aetherweave/Resources/MapArt/city_tonatitlan.bytes")
im.save(out, "JPEG", quality=92, subsampling=0); print(os.path.getsize(out) // 1024, "KB")
