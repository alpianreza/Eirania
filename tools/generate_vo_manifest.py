"""Generates w01_vo_manifest.json deterministically from Localization/{id-ID,en-US}/*.json.

Produces every offline VO clip entry required for W01_LETTER_FOREST (A-E) across:
- 2 universal voice profiles: VOICE_HERO_BOY (boy) and VOICE_HERO_GIRL (girl)
- 2 separate native locales: id-ID and en-US
- Zero hardcoded character names in spoken script (replaces {active_char_name} with universal "Sahabat"/"Friend" pause note).
"""

import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
OUT_PATH = ROOT / "unity-project" / "Assets" / "_Eirania" / "Resources" / "Contracts" / "w01_vo_manifest.json"
PROFILES = [
    ("VOICE_HERO_BOY", "boy"),
    ("VOICE_HERO_GIRL", "girl"),
]
LOCALES = ["id-ID", "en-US"]
FORBIDDEN_SPOKEN_NAMES = [
    "daru", "danis", "kinasih", "shafia",
    "narelo", "talina", "kiko", "bubu", "lala", "momo",
]


def spoken_line_no_char_name(text: str, locale: str) -> str:
    # Strip/neutralize {active_char_name} because universal VO never hardcodes custom character names.
    neutral = "Sahabat" if locale == "id-ID" else "Friend"
    return text.replace("{active_char_name}", neutral)


def build_manifest():
    entries = []
    seen_clip_keys = set()

    def add_entry(clip_key, category, locale, voice_profile, source_file, source_key, spoken_text, emotion="Neutral", target_wpm="115-125"):
        if clip_key in seen_clip_keys:
            return
        seen_clip_keys.add(clip_key)
        low = spoken_text.lower()
        for bad in FORBIDDEN_SPOKEN_NAMES:
            assert not re.search(rf"\b{bad}\b", low), f"Forbidden character name '{bad}' in spoken VO {clip_key}: {spoken_text}"
        entries.append({
            "clip_key": clip_key,
            "category": category,
            "locale": locale,
            "voice_profile": voice_profile,
            "source_file": source_file,
            "source_key": source_key,
            "spoken_text": spoken_text,
            "emotion": emotion,
            "target_wpm": target_wpm,
            "master_format": "WAV 48kHz 24-bit mono",
            "runtime_format": "OGG Vorbis 96-128kbps mono",
            "target_lufs": -16.0,
            "viseme_sidecar": clip_key.replace(".ogg", ".viseme.json"),
            "status": "PLANNED_M4",
        })

    # 1. LearningContent.json (A-E letters, anchor words, and EN bilingual bridge words)
    for locale in LOCALES:
        lc = json.loads((ROOT / "Localization" / locale / "LearningContent.json").read_text(encoding="utf-8"))
        for skill in lc["skills"]:
            sid = skill["skill_id"]
            upper = skill["uppercase"]
            anchor = skill["anchor_word"]
            audio = skill["audio"]
            for vp_id, folder in PROFILES:
                letter_key = audio[f"{folder}_letter"]
                word_key = audio[f"{folder}_word"]
                letter_line = f"Huruf {upper}! {skill['phonetic_sound']}" if locale == "id-ID" else f"Letter {upper}! {skill['phonetic_sound']}"
                add_entry(letter_key, "phonics_letter", locale, vp_id, f"Localization/{locale}/LearningContent.json", sid, letter_line, "Curious", "105-115")
                add_entry(word_key, "anchor_word", locale, vp_id, f"Localization/{locale}/LearningContent.json", sid, anchor, "Happy", "105-115")

            # Add bilingual English bridge vocab clips (for Indonesia-First BILINGUAL mode)
            if locale == "id-ID":
                en_word = skill["bilingual_concept"]["en_word"]
                slug = en_word.lower()
                for vp_id, folder in PROFILES:
                    bridge_key = f"en-US/{folder}/vocab_{slug}.ogg"
                    add_entry(bridge_key, "bilingual_bridge_en", "en-US", vp_id, "Localization/id-ID/LearningContent.json", f"{sid}.bilingual_en", en_word, "Happy", "105-115")

    # 2. Instructions.json (11 rows; templates remain parameterized notes for M4 splice/variant recording)
    emotion_map = {
        "w01.welcome": "Happy",
        "w01.prompt.upper_lower": "Curious",
        "w01.prompt.phonics_sound": "Curious",
        "w01.prompt.letter_object": "Curious",
        "w01.bilingual_bridge": "Happy",
        "feedback.wrong_1": "Encouraging",
        "feedback.hint_1": "Encouraging",
        "feedback.hint_2": "Encouraging",
        "feedback.correct": "Happy",
        "feedback.celebrate_ae": "Celebrating",
        "session.time_limit_rest": "Sleepy",
    }
    for locale in LOCALES:
        inst = json.loads((ROOT / "Localization" / locale / "Instructions.json").read_text(encoding="utf-8"))
        for key, val in inst.items():
            if key.startswith("_"):
                continue
            slug = key.replace(".", "_")
            for vp_id, folder in PROFILES:
                clip_key = f"{locale}/{folder}/inst_{slug}.ogg"
                add_entry(clip_key, "instruction", locale, vp_id, f"Localization/{locale}/Instructions.json", key, spoken_line_no_char_name(val, locale), emotion_map.get(key, "Neutral"))

    # 3. Stories.json (3 intro scenes)
    for locale in LOCALES:
        st = json.loads((ROOT / "Localization" / locale / "Stories.json").read_text(encoding="utf-8"))
        for sc in st["intro_scenes"]:
            sid = sc["scene_id"]
            text = spoken_line_no_char_name(sc["text"], locale)
            add_entry(sc["vo_clip_boy"], "story_intro", locale, "VOICE_HERO_BOY", f"Localization/{locale}/Stories.json", sid, text, "Excited")
            add_entry(sc["vo_clip_girl"], "story_intro", locale, "VOICE_HERO_GIRL", f"Localization/{locale}/Stories.json", sid, text, "Excited")

    entries.sort(key=lambda e: (e["locale"], e["voice_profile"], e["category"], e["clip_key"]))

    counts = {
        "total_clips": len(entries),
        "by_locale": {loc: sum(1 for e in entries if e["locale"] == loc) for loc in LOCALES},
        "by_profile": {vp: sum(1 for e in entries if e["voice_profile"] == vp) for vp, _ in PROFILES},
    }
    manifest = {
        "schema_version": "1.0.0",
        "world_id": "W01_LETTER_FOREST",
        "scope": "Letters A-E (Vertical Slice)",
        "voice_policy": {
            "universal_profiles_only": True,
            "separate_native_voices_per_locale": True,
            "no_hardcoded_character_names": True,
            "no_live_online_tts": True,
            "production_milestone": "M4",
        },
        "summary": counts,
        "clips": entries,
    }
    OUT_PATH.parent.mkdir(parents=True, exist_ok=True)
    OUT_PATH.write_text(json.dumps(manifest, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    print(f"GENERATED {OUT_PATH.relative_to(ROOT)}: total={counts['total_clips']} locale={counts['by_locale']} profile={counts['by_profile']}")


if __name__ == "__main__":
    build_manifest()
