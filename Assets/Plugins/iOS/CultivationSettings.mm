#import <Foundation/Foundation.h>
#import <Security/Security.h>
#include <cstdlib>
#include <cstring>
#include <climits>

static NSDictionary *SettingsQuery()
{
    return @{ (__bridge id)kSecClass: (__bridge id)kSecClassGenericPassword,
              (__bridge id)kSecAttrService: [[NSBundle mainBundle] bundleIdentifier],
              (__bridge id)kSecAttrAccount: @"cultivation.ui.settings.v1" };
}

extern "C" int CultivationReadSettings(void **output)
{
    *output = nullptr;
    @autoreleasepool {
        NSMutableDictionary *query = [NSMutableDictionary dictionaryWithDictionary:SettingsQuery()];
        query[(__bridge id)kSecReturnData] = @YES;
        query[(__bridge id)kSecMatchLimit] = (__bridge id)kSecMatchLimitOne;
        CFTypeRef item = nullptr;
        OSStatus status = SecItemCopyMatching((__bridge CFDictionaryRef)query, &item);
        if (status == errSecItemNotFound) return 0;
        if (status != errSecSuccess || !item) return -1;
        CFDataRef value = (CFDataRef)item;
        auto size = CFDataGetLength(value);
        if (size <= 0 || size > INT_MAX) {
            CFRelease(item);
            return -1;
        }
        void *bytes = std::malloc(size);
        if (bytes) std::memcpy(bytes, CFDataGetBytePtr(value), size);
        CFRelease(item);
        if (!bytes) return -1;
        *output = bytes;
        return (int)size;
    }
}

extern "C" void CultivationFreeSettings(void *bytes) { std::free(bytes); }

extern "C" int CultivationWriteSettings(const void *bytes, int size)
{
    @autoreleasepool {
        NSMutableDictionary *query = [NSMutableDictionary dictionaryWithDictionary:SettingsQuery()];
        if (size == 0) {
            OSStatus status = SecItemDelete((__bridge CFDictionaryRef)query);
            return status == errSecItemNotFound ? errSecSuccess : status;
        }
        NSDictionary *values = @{
            (__bridge id)kSecValueData: [NSData dataWithBytes:bytes length:size],
            (__bridge id)kSecAttrAccessible: (__bridge id)kSecAttrAccessibleWhenUnlockedThisDeviceOnly
        };
        OSStatus status = SecItemUpdate((__bridge CFDictionaryRef)query, (__bridge CFDictionaryRef)values);
        if (status != errSecItemNotFound) return status;
        [query addEntriesFromDictionary:values];
        return SecItemAdd((__bridge CFDictionaryRef)query, nullptr);
    }
}
