# Fork releases

This repository is a fork of the GitHub Actions runner that publishes its own linux-x64 runner package, built by the
[Fork release workflow](../../.github/workflows/fork-release.yml). Upstream's own release workflow (`release.yml`, "Runner CD")
is not used.

A fork release is exactly one upstream release tag plus the fork's own commits, never the fork's `main` as it stands.

## What the fork changes

| Change | Effect |
| --- | --- |
| `ACTIONS_RUNNER_RESULTS_URL_OVERRIDE` in the runner's environment | Actions receive its value as `ACTIONS_RESULTS_URL` instead of the one the service sends, so an action cache service of our own takes the cache traffic |
| Self-update skipped while that variable is set | A runner that uses the override never replaces itself with an upstream build |
| The release workflows and this document | New files only; they are not part of a release |

`src/runnerversion` is never changed: the runner reports upstream's version, which is what GitHub checks to decide whether a
runner is too old to get jobs.

## Tags and assets

| Item | Form | Example |
| --- | --- | --- |
| Tag and release name | `vX.Y.Z.N` | `v2.339.0.1` |
| Package | `actions-runner-linux-x64-X.Y.Z.N.tar.gz` | `actions-runner-linux-x64-2.339.0.1.tar.gz` |
| Digest | `actions-runner-linux-x64-X.Y.Z.N.tar.gz.sha256`, in `sha256sum` format | |
| Version the runner reports | `X.Y.Z` | `2.339.0` |

`X.Y.Z` is the upstream release tag the release is built on, and equals `src/runnerversion` in the release's tree; `N` counts the fork's releases of that version, from 1. The workflow picks
the next free `N` itself. The package has the same layout as upstream's linux-x64 asset: it is made by the same `dev.sh layout`
and `dev.sh package` steps, so it unpacks into `bin/`, `externals/`, `config.sh`, `run.sh` and the rest exactly as upstream's does.

Each release's tag points at a commit on its own branch, `fork-release/vX.Y.Z.N`, which holds the assembled commits. A tag and its
branch are never moved, deleted or reused, because consumers pin a release by its digest. A change to the fork on the same
upstream version is a new release with the next `N`. A publish that pushed its branch but failed to create the release leaves the
branch behind, and the next run takes the next `N`.

### Why this scheme

- **Not upstream's `vX.Y.Z`.** The fork already holds upstream's tags under those names, and a tag equal to the upstream version
  leaves no name for a second fork build of that version.
- **Not `vX.Y.Z-suffix`.** Semver reads anything after a `-` as a pre-release, and Renovate does not propose pre-releases to a
  pin on a stable version.
- **The full tag version in the asset names.** Renovate's `github-release-attachments` datasource finds the asset in a new release
  by replacing the old version with the new one in the asset's name, and reads the digest from the small `.sha256` file before it
  would download the package.

## How consumers pin a release

A consumer pins the fork release and its digest, and derives the runner version from it:

```bash
RUNNER_RELEASE="2.339.0.1"
RUNNER_SHA256="<64 hex digits from the .sha256 asset or the release notes>"
RUNNER_VERSION="${RUNNER_RELEASE%.*}"
tarball="actions-runner-linux-x64-$RUNNER_RELEASE.tar.gz"
curl -fsSL --retry 5 -o "$tarball" \
  "https://github.com/voron-software/github-actions-runner/releases/download/v$RUNNER_RELEASE/$tarball"
echo "$RUNNER_SHA256  $tarball" | sha256sum --check --quiet -
```

A stamp that records which build is unpacked has to record `RUNNER_RELEASE`, not `RUNNER_VERSION`, or a second fork release of
the same upstream version would be taken for the first.

The Renovate custom manager matches the four-part value, looks the release up in this repository, and compares versions with
`loose` versioning, because the default versioning coerces `2.339.0.1` to `2.339.0` and cannot tell two fork releases apart:

```json5
{
  customType: 'regex',
  matchStrings: ['RUNNER_RELEASE="(?<currentValue>\\d+\\.\\d+\\.\\d+\\.\\d+)"\\nRUNNER_SHA256="(?<currentDigest>[a-f0-9]{64})"'],
  currentValueTemplate: 'v{{{currentValue}}}',
  autoReplaceStringTemplate: 'RUNNER_RELEASE="{{{replace \'^v\' \'\' newValue}}}"\nRUNNER_SHA256="{{{newDigest}}}"',
  datasourceTemplate: 'github-release-attachments',
  depNameTemplate: 'voron-software/github-actions-runner',
  versioningTemplate: 'loose',
}
```

## How a release is assembled

The workflow builds from a tree it assembles, not from a branch of this repository:

1. It checks out upstream's release tag `vX.Y.Z`, fetched from actions/runner itself.
2. It takes the fork's own commits: the non-merge commits reachable from this repository's `main` (from the pull request's head
   on a pull request run) and not from actions/runner's `main`, fetched in the same run, oldest first.
3. It skips commits that touch only the release tooling (the `fork-*` workflows and this document) and cherry-picks the rest in
   order. A commit that mixes tooling with runner changes, or changes upstream's workflows, fails the run; so does a commit that
   does not apply, naming it. A commit that has become empty because upstream already has it is dropped.
4. It checks that `src/runnerversion` equals `X.Y.Z` and that every file differing from the tag was touched by a picked commit,
   and writes the picked commits and the diffstat against the tag to the job summary.
5. It builds, runs the L0 tests and packages that tree with `dev.sh`, as upstream's build does.

A pull request run is a dry run on upstream's latest release and publishes nothing. A dispatch from `main` also pushes the
assembled commits as `fork-release/vX.Y.Z.N` and creates the release on that commit.

## What `main` is for

`main` holds the fork's own commits on top of an upstream `main` commit, and is the source the workflow reads them from. It does
not have to contain any upstream release tag, and it is not what ships.

- Keep each fork change in commits of its own, with runner changes and release tooling in separate commits, and merge pull
  requests into `main` by squash or rebase: merge commits are not cherry-picked, so a conflict resolved inside one would be lost.
- Bringing upstream's `main` into `main` changes nothing that ships, because upstream's commits are never picked, so it is not
  part of the release procedure. Do it only when porting a fork commit is easier on a newer upstream base; the ported commit still
  has to apply to the upstream tag being released, which the pull request's dry run checks against upstream's latest release.

## Bringing in an upstream release

GitHub stops assigning jobs to a runner whose version is too far behind upstream's latest release, roughly 30 days. The fork's
runners do not update themselves, so each upstream release has to be released here and rolled out to consumers within days. The
[Fork upstream check workflow](../../.github/workflows/fork-upstream-check.yml) runs daily and fails while upstream's latest
release has no fork release. Every pull request also runs the assembly against upstream's latest release, so a patch that stops
applying shows up there first.

1. Run the Fork release workflow on `main` (Actions, Fork release, Run workflow) with `upstream_tag` set to the new release, for
   example `v2.340.0`. It must be a published, non-pre-release upstream release.
2. If the cherry-pick fails, port the named commit on `main` through a pull request whose run shows the assembly succeeding,
   then dispatch again.
3. The job summary shows `RUNNER_RELEASE` and `RUNNER_SHA256`. Bump the pin in each consumer.

## Limits

- Linux x64 only; upstream's other platforms are not built.
- The package is not signed, as upstream's linux packages are not; its integrity rests on the pinned sha256 and on the release
  being created only by this workflow from `main`.
