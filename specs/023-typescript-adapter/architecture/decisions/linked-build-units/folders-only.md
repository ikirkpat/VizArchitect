# Option: No match, point build units at folders

## Changes

| Layer | File | Change |
|---|---|---|
| Docs | `docs/cli/guides/read-code.md` | [CHANGED] tells users to point TypeScript build units at their folder |

## Trade-offs

- ✅ No code change in Core or the port.
- ⚠️ A build unit pointed at `package.json` or `tsconfig.json` (which OQ1 allows) gets a duplicate
  build unit added the first time another project links to it.
- ⚠️ The user has to know the rule.

## Shape

```text
Frontend/ui-kit   code path: src/ui-kit/package.json   (existing)
Frontend/ui-kit-2 code path: src/ui-kit                 (added by the link: duplicate)
```
