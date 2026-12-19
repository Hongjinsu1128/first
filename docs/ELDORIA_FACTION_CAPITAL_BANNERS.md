# Eldoria Faction Capital Banners

## Visual rules

- Each sovereign faction's capital displays a hanging banner on the strategic world map.
- The cloth background uses the faction's existing political color.
- Before a family heirloom is owned, the banner is plain: no crest, animal, crown, or other family mark.
- When the faction owns a family heirloom, its corresponding family identity is rendered as a temporary geometric crest.
- The geometric crest is a placeholder until authored heraldic artwork is available. Its identity is deterministic from the family heirloom ID.
- Banners remain visible at strategic zoom and are not part of the optional close-zoom settlement detail layer.

## Ownership and selection

- Family heirloom ownership is read from the authoritative territory records and their `heirloomOwnerFactionId`.
- Each faction persists `selectedFamilyHeraldryId` in its faction record.
- If no explicit selection exists, the first owned family heirloom ID is selected deterministically.
- The player can cycle among owned family heraldry from the domestic settlement panel.
- AI factions use the same ownership and deterministic default-selection rule.
- If a selected heirloom is no longer owned, rendering falls back to the first currently owned family heirloom. No unowned crest is shown.

## Scope

- The banner is attached to the sovereign capital, not every settlement.
- Existing faction color generation and campaign rules are unchanged.
- No new relics, gameplay bonuses, or map-generation sites are introduced.
