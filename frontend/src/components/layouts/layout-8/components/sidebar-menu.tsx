import { useCallback, type ReactNode } from 'react';
import { Link, useLocation } from 'react-router-dom';
import { MenuConfig, MenuItem } from '@/config/types';
import { cn } from '@/lib/utils';
import { useMenu } from '@/hooks/use-menu';
import { useRoleMenu } from '@/hooks/use-role-menu';
import { useIsMobile } from '@/hooks/use-mobile';
import { Button } from '@/components/ui/button';
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuSub,
  DropdownMenuSubContent,
  DropdownMenuSubTrigger,
  DropdownMenuTrigger,
} from '@/components/ui/dropdown-menu';
import {
  AccordionMenu,
  AccordionMenuClassNames,
  AccordionMenuGroup,
  AccordionMenuItem,
  AccordionMenuSub,
  AccordionMenuSubContent,
  AccordionMenuSubTrigger,
} from '@/components/ui/accordion-menu';

const mobileMenuClassNames: AccordionMenuClassNames = {
  root: 'px-3 space-y-0.5',
  group: 'gap-px',
  item: 'h-10 text-sm font-medium',
  subTrigger: 'h-10 text-sm font-medium',
  subContent: 'py-0',
};

function SidebarMenuMobile({ menuConfig }: { menuConfig: MenuConfig }) {
  const { pathname } = useLocation();

  const matchPath = useCallback(
    (path: string): boolean => {
      if (path && path === '/') {
        return path === pathname;
      }
      return !!path && pathname.startsWith(path);
    },
    [pathname],
  );

  const buildMenuItemChildren = (items: MenuConfig, level: number): ReactNode[] => {
    return items.map((item: MenuItem, index: number) => {
      if (item.disabled || item.heading || item.separator) {
        return null;
      }

      if (item.children) {
        const value = item.path || `child-${level}-${index}`;
        return (
          <AccordionMenuSub key={value} value={value}>
            <AccordionMenuSubTrigger>
              {item.icon && <item.icon className="size-4" />}
              <span>{item.title}</span>
            </AccordionMenuSubTrigger>
            <AccordionMenuSubContent
              type="single"
              collapsible
              parentValue={value}
              className="ps-2"
            >
              <AccordionMenuGroup>
                {buildMenuItemChildren(item.children, level + 1)}
              </AccordionMenuGroup>
            </AccordionMenuSubContent>
          </AccordionMenuSub>
        );
      }

      return (
        <AccordionMenuItem key={item.path || `${level}-${index}`} value={item.path || ''} asChild>
          <Link to={item.path || '#'} className="flex items-center gap-2">
            {item.icon && <item.icon className="size-4" />}
            <span>{item.title}</span>
          </Link>
        </AccordionMenuItem>
      );
    });
  };

  const buildMenu = (items: MenuConfig) => {
    return items.map((item: MenuItem, index: number) => {
      if (item.heading || item.separator || item.disabled) {
        return null;
      }

      if (item.children) {
        const value = item.path || `root-${index}`;
        return (
          <AccordionMenuSub key={value} value={value}>
            <AccordionMenuSubTrigger>
              {item.icon && <item.icon className="size-4" />}
              <span>{item.title}</span>
            </AccordionMenuSubTrigger>
            <AccordionMenuSubContent
              type="single"
              collapsible
              parentValue={value}
              className="ps-2"
            >
              <AccordionMenuGroup>
                {buildMenuItemChildren(item.children, 1)}
              </AccordionMenuGroup>
            </AccordionMenuSubContent>
          </AccordionMenuSub>
        );
      }

      return (
        <AccordionMenuItem key={item.path || `root-${index}`} value={item.path || ''} asChild>
          <Link to={item.path || '#'} className="flex items-center gap-2">
            {item.icon && <item.icon className="size-4" />}
            <span>{item.title}</span>
          </Link>
        </AccordionMenuItem>
      );
    });
  };

  return (
    <AccordionMenu
      selectedValue={pathname}
      matchPath={matchPath}
      type="multiple"
      classNames={mobileMenuClassNames}
    >
      {buildMenu(menuConfig)}
    </AccordionMenu>
  );
}

function SidebarMenuDesktop({ menuConfig }: { menuConfig: MenuConfig }) {
  const { pathname } = useLocation();
  const { isActive, hasActiveChild } = useMenu(pathname);

  const buildMenu = (items: MenuConfig) => {
    return items.map((item, index) => {
      if (item.heading || item.separator) return null;

      return (
        <div key={index} className="flex flex-col items-center">
          {item.children ? (
            <DropdownMenu>
              <DropdownMenuTrigger asChild>
                <Button
                  data-here={hasActiveChild(item.children) || undefined}
                  className={cn(
                    'flex flex-col items-center justify-center w-[60px] h-[60px] gap-1 rounded-lg shadow-none',
                    'text-xs font-medium text-secondary-foreground bg-transparent',
                    'hover:text-primary hover:bg-background hover:border-border',
                    'data-[state=open]:text-primary data-[state=open]:bg-background data-[state=open]:border-border',
                    'data-[here=true]:text-primary data-[here=true]:bg-background data-[here=true]:border-border',
                  )}
                >
                  {item.icon && <item.icon className="size-5!" />}
                  {item.title}
                </Button>
              </DropdownMenuTrigger>
              <DropdownMenuContent align="start" side="right" className="w-[200px]">
                <DropdownMenuLabel>{item.title}</DropdownMenuLabel>
                {buildMenuChildren(item.children)}
              </DropdownMenuContent>
            </DropdownMenu>
          ) : (
            <Link
              data-active={isActive(item.path) || undefined}
              to={item.path || '#'}
              className={cn(
                'flex flex-col items-center justify-center w-[62px] h-[60px] gap-1 p-2 rounded-lg',
                'text-xs font-medium text-muted-foreground bg-transparent',
                'hover:text-primary hover:bg-background hover:border-border',
                'data-[active=true]:text-primary data-[active=true]:bg-background data-[active=true]:border-border',
              )}
            >
              {item.icon && <item.icon className="size-5!" />}
              {item.title}
            </Link>
          )}
        </div>
      );
    });
  };

  const buildMenuChildren = (items: MenuConfig) => {
    return items.map((item, index) => {
      if (item.disabled) return null;
      if (item.separator) return <DropdownMenuSeparator key={index} />;
      if (item.children) {
        return (
          <DropdownMenuSub key={index}>
            <DropdownMenuSubTrigger data-here={hasActiveChild(item.children) || undefined}>
              {item.icon && <item.icon className="size-4 mr-2" />}
              {item.title}
            </DropdownMenuSubTrigger>
            <DropdownMenuSubContent className="w-[200px]">
              <DropdownMenuLabel>{item.title}</DropdownMenuLabel>
              {buildMenuChildren(item.children)}
            </DropdownMenuSubContent>
          </DropdownMenuSub>
        );
      }
      return (
        <DropdownMenuItem key={index} asChild>
          <Link to={item.path || '#'} className="flex items-center">
            {item.icon && <item.icon className="size-4 mr-2" />}
            {item.title}
          </Link>
        </DropdownMenuItem>
      );
    });
  };

  return (
    <div className="flex flex-col gap-2.5 grow kt-scrollable-y-auto max-h-[calc(100vh-5rem)] lg:max-h-[calc(100vh-6rem)]">
      {buildMenu(menuConfig)}
    </div>
  );
}

export function SidebarMenu() {
  const isMobile = useIsMobile();
  const menuConfig = useRoleMenu();

  if (isMobile) {
    return <SidebarMenuMobile menuConfig={menuConfig} />;
  }

  return <SidebarMenuDesktop menuConfig={menuConfig} />;
}