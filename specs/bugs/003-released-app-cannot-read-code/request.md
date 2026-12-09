# Request: the released apps read a build unit's code the way the app run from source does

**Source:** reported directly (bug 003, `symptoms.md` and `root-cause.md` in this folder)

A developer using the released command-line app on Linux (installed from the package, or run from
the release build's folder) reads a C# build unit's code, with a .NET SDK installed and the project
restored. The code is read, as it is when the app is run from source, and the developer can then
find the project's types. Today the read stops with a technical error and a long stack trace, the
command ends with exit code 1, and nothing is read. The released desktop app has the same gap.
Released builds have never been able to read code; it went unnoticed because day-to-day use runs
the app from source. When a project can't be loaded for any reason, including no .NET SDK being
installed at all, the build unit gets a reason the user can read instead of the command crashing.

## Breakdown

1. **How will a developer read a build unit's C# code with the released command-line app?** The
   same way as with the app run from source: asking to generate or refresh the build unit reads its
   project, loaded the way a build would load it, using the .NET SDK installed on the machine. The
   answer lists the build unit with the time its code was last read, and its types can then be
   found. **B** (today every read in a released build stops with "The build host could not be
   found at …", whatever SDK is installed)
   1. **What does the machine need for the released app to read code?** Only what the app run from
      source needs: a .NET SDK installed and the project restored. Nothing extra has to be copied
      or installed next to the released app. **B** (today a released build can't read code even
      when both are in place)
2. **How will a developer read a build unit's C# code with the released desktop app?** The same way
   as with the desktop app run from source, through the build unit's generate and refresh actions,
   with the same needs as 1.1. **B** (the released desktop app is missing the same part the
   command-line app is missing, so it can't read code either; how it shows the failure wasn't
   observed)
3. **How will a developer be told when a build unit's project can't be loaded?** As the language
   adapter's rules already say: the build unit gets a reason the user can read, telling them to
   check the .NET SDK is installed and the project has been restored. Asking to read it isn't a
   failure of the command: the command still answers, listing the build unit with its problem, and
   the other build units asked for are still read. **B** (today a failure to load the project that
   the app doesn't expect ends the command with "Unhandled exception: …", a stack trace and exit
   code 1, and no answer)
   1. **What happens when no .NET SDK is installed at all?** The same: the build unit gets the
      reason telling the user to check the .NET SDK is installed and the project has been restored,
      and the command still answers. **B** (today it ends with "Unhandled exception:
      System.ComponentModel.Win32Exception (2): An error occurred trying to start process 'dotnet'
      …", a stack trace, and no answer) (OQ1)

## Domain model

| Concept | Status |
|---|---|
| Build Unit | documented |
| Language Adapter | documented |
| Code Location | documented |
| Component | documented |
| System | documented |

The released app (the command-line or desktop app as a built release, rather than run from source)
is how the product reaches users, not a domain concept, so it isn't in the model.

**Read a build unit's code** (1, 2)
- Relationships: a developer asks the released app to generate or refresh a Build Unit; its
  Language Adapter reads the project at the Build Unit's code path, inside the System's Code
  Location, using the .NET SDK installed on the machine.
- Policies: the released apps read code **only if** a .NET SDK is installed and the project has been
  restored, exactly as the apps run from source do; nothing else is needed.
- Events: **when** the read finishes, the Build Unit has its code and the time it was last read.

**Report a project that can't be loaded** (3, 3.1)
- Relationships: the Language Adapter gives the Build Unit a reason the user can read.
- Policies: a project that can't be loaded, **for any reason**, including no .NET SDK being
  installed, is a problem with that Build Unit, **not** a failure of the command; the reason tells
  the user to check the .NET SDK is installed and the project has been restored.
- Events: **when** a load fails, the command still answers and still reads the other Build Units
  asked for.

## Domain changes

None. The Language Adapter's rules already say how code is read and what the user is told when a
project can't be loaded; this request makes the released apps follow them.

## Non-functional requirements

None.

## Open questions

- **OQ1** (3): A developer with no .NET SDK installed at all also gets an unhandled error with a
  stack trace when a build unit's code is read ("An error occurred trying to start process 'dotnet'"),
  and was going to be recorded as a separate bug. Answer 3 covers every project that can't be
  loaded, which would include that case. Should this fix cover it too, or should it stay a separate
  bug?
  - **Answer (2026-12-09):** Cover it here. Any project that can't be loaded, the no-SDK case
    included, gives the build unit the readable reason; no separate bug is recorded. Added as 3.1.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**, and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase (classes, files, tables, endpoints, services, frameworks). Everything is in domain language.

**Fixed while checking:** C4: OQ1 answered (cover the no-SDK case here), added as breakdown 3.1
and to the "Report a project that can't be loaded" policy. C2: Component was used in the reproduction (the build unit is added to a
component) but missing from the model, so it was added. C5: the request names the error messages
users see, exactly as shown, and nothing about the parts of the product behind them.
