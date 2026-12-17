<#
.SYNOPSIS
    一键同步上游 XinLinYu/mechrevo-console 到本地玄派16N 定制仓库。

.DESCRIPTION
    流程：定位 git -> 检查工作区 -> fetch -> 预览上游新提交与改动文件 -> 标出与本地定制重叠的高风险文件 -> 确认后 merge 上游。

    为什么用 merge 而不是 rebase：
    本机 git 2.56.1.windows.2 执行 git rebase 会报 "error: could not mark as interactive"，
    并直接把整个 .git 目录弄丢（已实测复现），因此本脚本禁用 rebase，改用 merge --no-ff：
    冲突只需解决一次，失败可用 git merge --abort 完整回退，历史保留"上游 + 你的定制"两条线。

    上游基准用 FETCH_HEAD（fetch 必然更新），不依赖 origin/main 这类可能不存在的 remote-tracking 引用。
    git 不在 PATH 时自动从常见安装路径查找。

.PARAMETER Yes
    跳过交互确认，直接执行 merge。

.PARAMETER DryRun
    只 fetch 并预览，不改动本地，也不提问。

.PARAMETER Remote
    远程名，默认 origin。

.PARAMETER Branch
    上游分支，默认 main。

.EXAMPLE
    .\tools\sync-upstream.ps1
    预览上游改动，确认后再决定是否合并。

.EXAMPLE
    .\tools\sync-upstream.ps1 -Yes
    无人值守：有更新就直接合并。

.EXAMPLE
    .\tools\sync-upstream.ps1 -DryRun
    只看上游有什么新东西，绝不改动本地。

.NOTES
    作者：Kcs
#>
[CmdletBinding()]
param(
    [switch]$Yes,
    [switch]$DryRun,
    [string]$Remote = 'origin',
    [string]$Branch = 'main'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Write-Step { param([string]$Text) Write-Host "== $Text" -ForegroundColor Cyan }
function Write-Ok { param([string]$Text) Write-Host "   $Text" -ForegroundColor Green }
function Write-Warn2 { param([string]$Text) Write-Host "   $Text" -ForegroundColor Yellow }
function Write-Bad { param([string]$Text) Write-Host "   $Text" -ForegroundColor Red }
function Write-Dim { param([string]$Text) Write-Host "     $Text" -ForegroundColor DarkGray }

# ---------- git 定位 ----------
# 本机 git 可能未加入 PATH（winget 装到 %ProgramFiles%\Git\cmd），因此做路径兜底。
function Resolve-GitExe {
    $cmd = Get-Command git -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }

    $candidates = @(
        (Join-Path $env:ProgramFiles 'Git\cmd\git.exe'),
        (Join-Path $env:ProgramFiles 'Git\bin\git.exe'),
        (Join-Path $env:LOCALAPPDATA 'Programs\Git\cmd\git.exe'),
        (Join-Path ${env:ProgramFiles(x86)} 'Git\cmd\git.exe')
    )
    foreach ($c in $candidates) {
        if ($c -and (Test-Path -LiteralPath $c)) { return $c }
    }
    return ''
}

$script:GitExe = Resolve-GitExe
if ($script:GitExe -eq '') {
    Write-Bad '未找到 git。请安装 Git for Windows（winget install Git.Git），或把 git 加入 PATH。'
    exit 2
}

# ---------- 通用 git 调用 ----------
# git 会把正常信息（如 fetch 进度、merge 摘要）写到 stderr。在 Stop 策略下这些会被当成终止错误，
# 因此统一用该包装器：临时放宽策略，把 stderr 转成普通字符串，并保留退出码。
function Invoke-Git {
    param([Parameter(ValueFromRemainingArguments = $true)][string[]]$GitArgs)
    $prev = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $lines = & $script:GitExe @GitArgs 2>&1 | ForEach-Object { "$_" }
        $code = $LASTEXITCODE
    }
    finally {
        $ErrorActionPreference = $prev
    }
    return [pscustomobject]@{
        Output = @($lines | Where-Object { $_ -ne '' })
        Code   = $code
    }
}

function Get-GitLine {
    param([Parameter(ValueFromRemainingArguments = $true)][string[]]$GitArgs)
    $r = Invoke-Git @GitArgs
    if ($r.Code -ne 0 -or $r.Output.Count -eq 0) { return '' }
    return ([string]$r.Output[0]).Trim()
}

function Write-GitOutput {
    param($Result)
    $Result.Output | ForEach-Object { Write-Dim $_ }
}

if ($Yes -and $DryRun) {
    Write-Bad '-Yes 与 -DryRun 不能同时使用。'
    exit 2
}

# ---------- 0. 仓库定位 ----------
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoRoot = Split-Path -Parent $scriptDir

Push-Location $repoRoot
try {
    if ((Invoke-Git rev-parse --is-inside-work-tree).Code -ne 0) {
        Write-Bad "当前目录不是 git 仓库：$repoRoot"
        exit 2
    }

    # ---------- 1. 工作区检查 ----------
    Write-Step '检查工作区'
    $status = Invoke-Git status --porcelain
    if ($status.Output.Count -gt 0) {
        Write-Warn2 "工作区有 $($status.Output.Count) 项未提交改动："
        $status.Output | Select-Object -First 10 | ForEach-Object { Write-Dim $_ }
        if ($status.Output.Count -gt 10) { Write-Dim "...（共 $($status.Output.Count) 项）" }
        Write-Bad '为避免同步冲掉你的改动，已中止。请先 commit 或 git stash 后再执行。'
        exit 3
    }
    $currentBranch = Get-GitLine rev-parse --abbrev-ref HEAD
    Write-Ok '工作区干净'
    Write-Ok "当前分支：$currentBranch"

    # ---------- 2. fetch ----------
    Write-Step "拉取 $Remote/$Branch"
    $fetch = Invoke-Git fetch $Remote $Branch --prune
    if ($fetch.Code -ne 0) {
        Write-GitOutput $fetch
        Write-Bad 'fetch 失败（网络或远程不可达），未做任何改动。'
        exit 4
    }
    Write-Ok 'fetch 完成'

    $upstream = Get-GitLine rev-parse FETCH_HEAD
    if ($upstream -eq '') {
        Write-Bad '无法确定上游最新提交（FETCH_HEAD 为空），已中止。'
        exit 4
    }
    $shortUp = $upstream.Substring(0, [Math]::Min(7, $upstream.Length))
    Write-Ok "上游最新：$shortUp"

    # ---------- 3. ahead / behind ----------
    $behindRaw = Get-GitLine rev-list --count "HEAD..$upstream"
    $aheadRaw = Get-GitLine rev-list --count "$upstream..HEAD"
    if ($behindRaw -notmatch '^\d+$' -or $aheadRaw -notmatch '^\d+$') {
        Write-Bad '无法计算与上游的提交差异，已中止。'
        exit 4
    }
    $behind = [int]$behindRaw
    $ahead = [int]$aheadRaw

    Write-Step '版本对比'
    Write-Ok "上游领先本地：$behind 个提交"
    Write-Ok "本地领先上游：$ahead 个提交（你的定制）"

    if ($behind -eq 0) {
        Write-Ok '已是最新，无需同步。'
        exit 0
    }

    # ---------- 4. 预览 ----------
    $base = Get-GitLine merge-base HEAD $upstream

    Write-Step "上游新增提交（$behind 个）"
    Write-GitOutput (Invoke-Git log --oneline --no-decorate "HEAD..$upstream")

    Write-Step '上游改动文件'
    if ($base -ne '') {
        # 看"上游自共同祖先以来改了什么"，而不是 HEAD..upstream（那会把本地独有文件显示成删除）
        Write-GitOutput (Invoke-Git diff --stat "$base..$upstream")
    }
    else {
        Write-GitOutput (Invoke-Git diff --stat "HEAD..$upstream")
    }

    # ---------- 5. 冲突风险预判 ----------
    Write-Step '冲突风险预判'
    if ($base -eq '') {
        Write-Warn2 '与上游没有共同祖先，无法预判冲突；继续可能大面积冲突。'
    }
    else {
        $mine = @((Invoke-Git diff --name-only "$base..HEAD").Output)
        $theirs = @((Invoke-Git diff --name-only "$base..$upstream").Output)
        $overlap = @($theirs | Where-Object { $mine -contains $_ })

        if ($overlap.Count -eq 0) {
            Write-Ok '上游改动与你的定制没有重叠，合并预计无冲突。'
        }
        else {
            Write-Warn2 "有 $($overlap.Count) 个文件双方都改过，合并可能需要手工解决："
            $overlap | ForEach-Object { Write-Host "     * $_" -ForegroundColor Yellow }
        }
    }

    if ($DryRun) {
        Write-Step '演练模式：仅预览，未执行合并'
        exit 0
    }

    # ---------- 6. 确认 ----------
    if (-not $Yes) {
        $answer = Read-Host '   是否现在合并上游？(y/N)'
        if ($answer -notmatch '^(y|yes)$') {
            Write-Warn2 '已取消，未做任何改动。'
            exit 0
        }
    }

    # ---------- 7. merge ----------
    $startHead = Get-GitLine rev-parse HEAD
    Write-Step '合并上游'

    if ($ahead -eq 0) {
        # 本地没有独有提交，直接快进
        $merge = Invoke-Git merge --ff-only $upstream
    }
    else {
        $msg = "chore(sync): merge upstream $shortUp"
        $merge = Invoke-Git merge --no-ff -m $msg $upstream
    }
    Write-GitOutput $merge

    if ($merge.Code -ne 0) {
        $conflicts = @((Invoke-Git diff --name-only --diff-filter=U).Output)
        if ($conflicts.Count -gt 0) {
            Write-Bad '合并存在冲突，尚未完成：'
            $conflicts | ForEach-Object { Write-Host "     ! $_" -ForegroundColor Red }
            Write-Host ''
            Write-Warn2 '处理方式：'
            Write-Host '       1) 手工编辑上述文件，解决冲突标记' -ForegroundColor DarkGray
            Write-Host '       2) git add <文件>' -ForegroundColor DarkGray
            Write-Host '       3) git commit  -- 完成合并' -ForegroundColor DarkGray
            Write-Host "       放弃并回到同步前状态：git merge --abort" -ForegroundColor DarkGray
        }
        else {
            Write-Warn2 "合并未成功，请查看上方 git 输出；回到同步前状态：git merge --abort"
        }
        exit 5
    }

    # ---------- 8. 结果校验 ----------
    # 不信任退出码，直接验证上游提交是否真的进入了当前分支。
    $ancestor = Invoke-Git merge-base --is-ancestor $upstream HEAD
    if ($ancestor.Code -ne 0) {
        Write-Bad '合并命令返回成功，但上游提交并未进入当前分支，请人工检查。'
        Write-Dim "同步前 HEAD：$startHead"
        exit 6
    }

    Write-Step '同步完成'
    Write-Ok ('HEAD：' + (Get-GitLine log --oneline -1))
    $afterRaw = Get-GitLine rev-list --count "$upstream..HEAD"
    if ($afterRaw -match '^\d+$') {
        Write-Ok "本地领先上游 $afterRaw 个提交（你的定制与本次合并）。"
    }
    Write-Ok '建议随后跑一次构建验证。'
    exit 0
}
finally {
    Pop-Location
}
