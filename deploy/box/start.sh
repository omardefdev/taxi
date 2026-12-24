# The start of the box. Nothing in it may open a connection to the outside: not its engine, and not a container.
set -eu
for tables in iptables ip6tables; do
  $tables -t mangle -A POSTROUTING -o eth0 -m conntrack --ctstate NEW -j DROP
done
# The engine gives bounds of memory to its containers. For that no process may stand at the top of the tree.
if [ -f /sys/fs/cgroup/cgroup.controllers ]; then
  mkdir -p /sys/fs/cgroup/box
  while read -r process; do echo "$process" > /sys/fs/cgroup/box/cgroup.procs || true; done < /sys/fs/cgroup/cgroup.procs
  for one in $(cat /sys/fs/cgroup/cgroup.controllers); do echo "+$one" > /sys/fs/cgroup/cgroup.subtree_control; done
fi
ssh-keygen -A
install -d -m 700 -o owner -g owner /home/owner/.ssh
install -m 600 -o owner -g owner /run/box/key.pub /home/owner/.ssh/authorized_keys
rm -f /var/run/docker.pid
dockerd --host=unix:///var/run/docker.sock &
exec /usr/sbin/sshd -D -e
