; Windows x64 MASM. Read two integer amounts and display their sum.
option casemap:none
extern printf:proc
extern scanf:proc
.data
prompt db "Enter two amounts (rubles): ",0
fmt db "%d %d",0
result db "Total: %lld RUB",10,0
bad db "Invalid input or negative amount.",10,0
a dd 0
b dd 0
.code
public main
main proc
    sub rsp, 40
    lea rcx, prompt
    call printf
    lea rcx, fmt
    lea rdx, a
    lea r8, b
    call scanf
    cmp eax, 2
    jne invalid
    cmp a, 0
    jl invalid
    cmp b, 0
    jl invalid
    movsxd rdx, a
    movsxd rax, b
    add rdx, rax
    lea rcx, result
    call printf
    xor eax, eax
    jmp done
invalid:
    lea rcx, bad
    call printf
    mov eax, 1
done:
    add rsp, 40
    ret
main endp
end
