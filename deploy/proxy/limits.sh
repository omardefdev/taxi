# limits.sh: one line of the module for the limits is changed, after go.sum has checked it and before the build.
# The module reads the clock twice. A request between the two readings, on the edge of the window, was not
# allowed yet, had nothing left to wait for, and so passed without being counted. Now it waits.
set -eu
file=vendor/github.com/mholt/caddy-ratelimit/ringbuffer.go
sed -i 's|^\treturn \(r\.ring\[r\.cursor\]\.Add(r\.window)\.Sub(now())\)$|\t// Changed for the proxy of taxi: never 0, which means "allowed".\n\treturn max(\1, 1)|' "$file"
[ "$(grep -c '^	return max(r\.ring\[r\.cursor\]\.Add(r\.window)\.Sub(now()), 1)$' "$file")" = 1 ] || { echo "The line of the module is another one" >&2; exit 1; }
