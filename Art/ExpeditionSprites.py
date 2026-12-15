"""Gameplay-scale roster, field landmarks, and equipment using Ren 18's pose grid."""
import DrawGlasswake as a
import DrawRen18 as ren

def draw_worn(item):
    kind=item["wornArt"]
    shade,base,light=a.ICON_PALETTES[item["iconStyle"]]
    icon=silhouette(item)
    form=FORM.get(item["id"],kind)
    token=a.scale_sprite(icon,9,9)
    gem=a.scale_sprite(icon,6,6)
    def layer(pose,f):
        pad=8 if kind in ('sword','wand') else 0
        p=a.Raster(32+2*pad,28+2*pad)
        dx,dy,_=ren.offsets(pose,f)
        hand=tuple(v+pad for v in ren.grip(pose,f))
        if kind in ("sword","wand"):
            tip=ren.weapon_tip(pose,f,hand,kind,padded=True)
            if form in ("spear","axe"):
                a.weapon(p,"lance" if form=="spear" else "axe",hand,tip,light)
            else:
                ren.blade(p,hand,tip,kind,light,base)
            if form=="twin":
                ren.blade(p,(hand[0]+3,hand[1]+1),(tip[0]+3,tip[1]+2),kind,light,base)
            if form=="lens":p.stamp(gem,tip[0]-3,tip[1]-3)
            p.box(*hand,2,2,"edb37c")
        elif kind=="circlet":
            x,y=(15,20) if pose=="fallen" else (10+dx,6+dy)
            p.box(x,y,10,2,shade)
            p.box(x+1,y,8,1,base)
            p.stamp(gem,x+4,y-2)
        elif form=="shoes":
            if pose=="fallen":p.stamp(token,20,16)
            else:
                _,_,step=ren.offsets(pose,f)
                for x,sign in ((10,1),(17,-1)):
                    y=24-max(0,step*sign)
                    p.box(x+2,y-3,3,4,shade);p.box(x+2,y-3,3,1,light)
                    p.box(x,y,5,2,base);p.box(x+1,y,3,1,light)
        elif form in ("vest","mantle","sash"):
            p.stamp(token,12+dx,16+dy)
        else:
            x,y=(14,18) if pose=="fallen" else (5+dx,15+dy) if kind=="shield" else (14+dx,16+dy)
            p.stamp(token,x,y)
        return p
    ren.sheet(layer).save("gear_"+item["art"]+"_"+str(item["tier"]))

def tree(region):
    from ApprovedArt import landmark
    return landmark(4+a.REGIONS.index(region),30,32)

def dressed_keep(index,region):
    from ApprovedArt import landmark
    return landmark((0,1,3,2)[index],208 if index==0 else 115,184 if index==0 else 104)

# The silhouette describes the actual object. Combat slots stay independent of this vocabulary.
FORMS = {
    "shoes":"woven_slippers", "vest":"padded_vest desperate_ward", "mantle":"bloodward",
    "sash":"rally_sash dodge_wrap", "brace":"focus_brace", "buckle":"reserve_buckle",
    "lantern":"mana_lantern", "clock":"cinder_clock", "whistle":"crew_whistle",
    "flask":"poison_ward regen_ward", "bell":"guard_bell cleanse_bell",
    "lens":"longview luck_charm mark_mirror echo_glass", "ring":"mark_ring secondary_signet",
    "cord":"amber_thread lucky_cord snare_knot break_knot", "coil":"storm_coil focus_coil",
    "drop":"wellspring overflow_charm regen_seed", "badge":"aftershock_badge counter_seal fire_seal ward_charm",
    "pin":"silence_pin frost_pin decoy_pin pierce_pin red_clasp eventide_brooch",
    "coin":"luck_coin flurry_token escort_token", "crystal":"brightstone lesson_stone fault_talisman",
    "pact":"leech_vow crit_oath crosscut_pact", "bottle":"relay_charm dodge_charm step_charm",
    "feather":"execute_mark blood_spur", "flag":"handoff_standard secondary_flag tempo_flag",
    "knife":"signal_knife leech_fang crit_blade", "axe":"break_axe", "spear":"pierce_spear",
    "twin":"flurry_blade", "rapier":"tempo_blade", "sword":"ash_sword execute_blade desperate_edge gloaming_edge",
    "shield":"escort_shield guard_shield ward_shield cleanse_ward stout_buckler",
    "rod":"focus_rod fire_rod frost_rod poison_wand",
}
FORMS["rod"] += " reed_wand"
FORMS["drop"] += " heart_seed"
FORMS["brace"] += " iron_grip"
FORMS["crystal"] += " spellglass pulse_stone"
FORMS["vest"] += " marrow_vest"
FORMS["badge"] += " flashover"
FORMS["badge"] += " wild_crown"
FORMS["lantern"] += " pyre"
FORMS["coin"] += " second_sun"
FORMS["coil"] += " crimson_engine"
FORMS["drop"] += " bottomless"
FORMS["feather"] += " borrowed"
FORMS["clock"] += " broken_clock"
FORMS["pact"] += " receipt"
FORMS["pact"] += " devil"
FORMS["sword"] += " glass"
FORMS["badge"] += " hollow"
FORMS["flag"] += " lonely"
FORMS["cord"] += " hart_seed"
FORMS["pin"] += " red_key"
FORMS["crystal"] += " dawn"
FORMS["mantle"] += " phoenix_form"
FORMS["shield"] += " knight_form"
FORMS["lens"] += " star_form"
FORM={item:key for key,ids in FORMS.items() for item in ids.split()}

def silhouette(item):
    form=FORM.get(item["id"])
    if form is None:return a.draw_item_icon(item)
    from ApprovedArt import icon
    return icon(form,item["iconStyle"],FORMS[form].split().index(item["id"]))

# Lesson artwork uses the same outlined objects and surface shading as equipment.
# The outer marks identify the kind of action represented by each lesson.
LESSONS = {
    "item_low_cut": ("knife","ironleaf","slash"),
    "item_spark": ("rod","cinder","ember"),
    "item_soothe": ("bottle","sunseed","cross"),
    "item_grit": ("shield","oathwood","cross"),
    "item_riptide": ("spear","rime","wave"),
    "item_twin": ("twin","ironleaf","slash"),
    "item_briarhand": ("cord","briar","thorn"),
    "item_mirror_mark": ("lens","mirror","glint"),
    "item_rout": ("flag","hourglass","slash"),
    "item_sunfall_arc": ("axe","solstice","ember"),
    "item_wardlight": ("shield","mirror","glint"),
    "item_star_collapse": ("crystal","amethyst","glint"),
    "item_bloodglass": ("pin","cinder","cross"),
    "item_clearmind": ("ring","mirror","wave"),
    "item_chronicle": ("clock","hourglass","glint"),
}

def lesson_icon(texture):
    from ApprovedArt import icon
    form,palette,sign=LESSONS[texture]
    dark,mid,light=a.ICON_PALETTES[palette]
    pic=a.Raster(24,24)
    pic.stamp(a.scale_sprite(icon(form,palette,0),19,19),0,4)
    pic.shape([(17,1),(21,1),(23,3),(23,8),(21,10),(17,10),(15,8),(15,3)],a.INK)
    pic.poly([(17,2),(21,2),(22,4),(22,8),(20,9),(17,9),(16,7),(16,4)],dark)
    paths={
        "slash":(((17,8),(21,3)),((18,8),(21,4))),
        "ember":(((17,7),(19,3),(21,7),(19,8),(17,7)),),
        "cross":(((17,5),(21,5)),((19,3),(19,8))),
        "wave":(((17,6),(18,4),(20,6),(21,4)),),
        "thorn":(((17,8),(20,3)),((17,4),(19,5),(21,5))),
        "glint":(((17,5),(21,5)),((19,3),(19,7))),
    }
    for path in paths[sign]:
        for start,end in zip(path,path[1:]):pic.line(*start,*end,light)
    pic.box(19,6,1,1,mid)
    return pic

def reward_icon(pic):
    """Unify the edge treatment of equipment, pickups and lesson illustrations."""
    return a.outlined(pic)
