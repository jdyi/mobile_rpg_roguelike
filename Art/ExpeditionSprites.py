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
        p=a.Raster(32,28)
        dx,dy,_=ren.offsets(pose,f)
        hand=ren.grip(pose,f)
        if kind in ("sword","wand"):
            tip=ren.weapon_tip(pose,f,hand,kind)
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
FORM={item:key for key,ids in FORMS.items() for item in ids.split()}

def silhouette(item):
    form=FORM.get(item["id"])
    if form is None:return a.draw_item_icon(item)
    from ApprovedArt import icon
    return icon(form,item["iconStyle"],FORMS[form].split().index(item["id"]))
